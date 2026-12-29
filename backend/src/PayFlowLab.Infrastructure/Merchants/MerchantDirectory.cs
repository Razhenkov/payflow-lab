using Microsoft.EntityFrameworkCore;
using PayFlowLab.Application.Merchants.Contracts;
using PayFlowLab.Domain.Merchants;
using PayFlowLab.Infrastructure.Persistence;

namespace PayFlowLab.Infrastructure.Merchants;

/// <summary>Implements the Merchants module's public lookup contract with a read-only projection.</summary>
public sealed class MerchantDirectory : IMerchantDirectory
{
    private readonly PayFlowLabDbContext _dbContext;

    public MerchantDirectory(PayFlowLabDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<MerchantSnapshot?> FindAsync(string merchantId, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(merchantId, out var id))
        {
            return null;
        }

        var row = await _dbContext.Merchants
            .AsNoTracking()
            .Where(m => m.Id == id)
            .Select(m => new { m.Id, m.Name, m.Status, m.DefaultCurrency })
            .FirstOrDefaultAsync(cancellationToken);

        return row is null
            ? null
            : new MerchantSnapshot(row.Id, row.Name, row.Status == MerchantStatus.Active, row.DefaultCurrency.Code);
    }
}
