using Microsoft.EntityFrameworkCore;

namespace PayFlowLab.Infrastructure.Persistence;

public class PayFlowLabDbContext : DbContext
{
    public PayFlowLabDbContext(DbContextOptions<PayFlowLabDbContext> options)
        : base(options)
    {
    }
}
