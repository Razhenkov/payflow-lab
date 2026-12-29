using Microsoft.EntityFrameworkCore;
using PayFlowLab.Domain.Merchants;
using PayFlowLab.Domain.Transactions;

namespace PayFlowLab.Infrastructure.Persistence;

public class PayFlowLabDbContext : DbContext
{
    public PayFlowLabDbContext(DbContextOptions<PayFlowLabDbContext> options)
        : base(options)
    {
    }

    public DbSet<Transaction> Transactions => Set<Transaction>();

    public DbSet<Merchant> Merchants => Set<Merchant>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(PayFlowLabDbContext).Assembly);
    }
}
