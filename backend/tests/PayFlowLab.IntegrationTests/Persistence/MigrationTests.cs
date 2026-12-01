using Microsoft.EntityFrameworkCore;
using PayFlowLab.IntegrationTests.Infrastructure;

namespace PayFlowLab.IntegrationTests.Persistence;

public class MigrationTests
{
    [Fact]
    public async Task Model_HasNoChangesMissingFromMigrations()
    {
        await using var context = await PostgresDatabase.CreateDbContextAsync();

        Assert.False(
            context.Database.HasPendingModelChanges(),
            "The EF model has changed. Run 'dotnet ef migrations add <Name>' from backend/.");
    }

    [Fact]
    public async Task AllMigrations_AreApplied()
    {
        await using var context = await PostgresDatabase.CreateDbContextAsync();

        Assert.Empty(await context.Database.GetPendingMigrationsAsync());
        Assert.Contains(await context.Database.GetAppliedMigrationsAsync(), m => m.EndsWith("_InitialTransactions"));
    }
}
