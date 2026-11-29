using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace PayFlowLab.Infrastructure.Persistence;

public class PayFlowLabDbContextFactory : IDesignTimeDbContextFactory<PayFlowLabDbContext>
{
    public PayFlowLabDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
            ?? "Host=localhost;Port=5432;Database=payflowlab;Username=postgres;Password=CHANGE_ME";

        var optionsBuilder = new DbContextOptionsBuilder<PayFlowLabDbContext>();
        optionsBuilder.UseNpgsql(connectionString);

        return new PayFlowLabDbContext(optionsBuilder.Options);
    }
}
