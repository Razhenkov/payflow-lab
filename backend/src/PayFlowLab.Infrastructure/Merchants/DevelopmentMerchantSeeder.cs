using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using PayFlowLab.Application.Common;
using PayFlowLab.Domain.Common;
using PayFlowLab.Domain.Merchants;
using PayFlowLab.Infrastructure.Persistence;

namespace PayFlowLab.Infrastructure.Merchants;

/// <summary>
/// Inserts fictional merchants with fixed IDs for local development, so defaults (e.g. the web app's
/// purchase form) work out of the box. Idempotent: existing merchants are left untouched.
/// </summary>
public static class DevelopmentMerchantSeeder
{
    public static readonly Guid CoffeeShopId = Guid.Parse("11111111-1111-7111-8111-111111111111");
    public static readonly Guid BookstoreId = Guid.Parse("22222222-2222-7222-8222-222222222222");

    public static async Task SeedDevelopmentMerchantsAsync(
        this IServiceProvider services,
        CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<PayFlowLabDbContext>();
        var timeProvider = scope.ServiceProvider.GetService<TimeProvider>() ?? TimeProvider.System;
        var now = timeProvider.GetUtcNowMicroseconds();

        var seeds = new[]
        {
            Merchant.CreateWithId(CoffeeShopId, "Simulated Coffee Shop", "BG", Currency.Create("EUR"), "5814", now),
            Merchant.CreateWithId(BookstoreId, "Simulated Bookstore", "DE", Currency.Create("EUR"), "5942", now)
        };

        var ids = seeds.Select(s => s.Id).ToArray();
        var existing = await dbContext.Merchants
            .Where(m => ids.Contains(m.Id))
            .Select(m => m.Id)
            .ToListAsync(cancellationToken);

        // One insert per merchant: another instance starting at the same time may insert the same
        // merchant between the check above and the insert. That isn't an error; the merchant exists.
        foreach (var merchant in seeds.Where(s => !existing.Contains(s.Id)))
        {
            dbContext.Merchants.Add(merchant);
            try
            {
                await dbContext.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException ex) when (IsPrimaryKeyViolation(ex))
            {
                // Inserted concurrently by another instance.
            }
            finally
            {
                dbContext.ChangeTracker.Clear();
            }
        }
    }

    private static bool IsPrimaryKeyViolation(DbUpdateException ex) =>
        ex.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: "pk_merchants"
        };
}
