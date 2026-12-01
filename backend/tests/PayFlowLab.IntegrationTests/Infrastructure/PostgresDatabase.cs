using Microsoft.EntityFrameworkCore;
using PayFlowLab.Infrastructure.Persistence;
using Testcontainers.PostgreSql;

namespace PayFlowLab.IntegrationTests.Infrastructure;

/// <summary>
/// One PostgreSQL container shared by the whole test run, started on first use and migrated once.
/// Testcontainers removes the container when the test process exits. Requires a running Docker engine.
/// </summary>
public static class PostgresDatabase
{
    public const string Image = "postgres:17-alpine";

    private static readonly Lazy<Task<string>> Started = new(StartAsync, LazyThreadSafetyMode.ExecutionAndPublication);

    public static Task<string> GetConnectionStringAsync() => Started.Value;

    /// <summary>Synchronous accessor for places that cannot await (WebApplicationFactory configuration).</summary>
    public static string ConnectionString => Started.Value.GetAwaiter().GetResult();

    public static async Task<PayFlowLabDbContext> CreateDbContextAsync() =>
        CreateDbContext(await GetConnectionStringAsync());

    public static PayFlowLabDbContext CreateDbContext(string connectionString) =>
        new(new DbContextOptionsBuilder<PayFlowLabDbContext>().UseNpgsql(connectionString).Options);

    private static async Task<string> StartAsync()
    {
        var container = new PostgreSqlBuilder(Image).Build();
        await container.StartAsync();

        var connectionString = container.GetConnectionString();

        await using var dbContext = CreateDbContext(connectionString);
        await dbContext.Database.MigrateAsync();

        return connectionString;
    }
}
