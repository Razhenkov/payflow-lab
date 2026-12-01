using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace PayFlowLab.Infrastructure.Persistence;

public static class DatabaseMigrationExtensions
{
    /// <summary>
    /// Applies pending EF Core migrations. Intended for local development only; other
    /// environments apply migrations explicitly (<c>dotnet ef database update</c> or a SQL script).
    /// </summary>
    public static async Task ApplyDatabaseMigrationsAsync(
        this IServiceProvider services,
        CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<PayFlowLabDbContext>();
        await dbContext.Database.MigrateAsync(cancellationToken);
    }
}
