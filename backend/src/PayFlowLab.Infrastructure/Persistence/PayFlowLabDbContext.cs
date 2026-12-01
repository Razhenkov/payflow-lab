using Microsoft.EntityFrameworkCore;
using PayFlowLab.Domain.Transactions;

namespace PayFlowLab.Infrastructure.Persistence;

public class PayFlowLabDbContext : DbContext
{
    public PayFlowLabDbContext(DbContextOptions<PayFlowLabDbContext> options)
        : base(options)
    {
    }

    public DbSet<Transaction> Transactions => Set<Transaction>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(PayFlowLabDbContext).Assembly);
    }
}
