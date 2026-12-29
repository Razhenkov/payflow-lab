namespace PayFlowLab.Application.Merchants.Contracts;

/// <summary>
/// The Merchants module's public, read-only contract. Other modules use this (never the Merchants
/// entities, repository or tables) to look up merchants.
/// </summary>
public interface IMerchantDirectory
{
    /// <summary>
    /// Finds a merchant by the identifier other modules store (e.g. on transactions).
    /// Returns null when it doesn't exist, including when the value isn't a GUID.
    /// </summary>
    Task<MerchantSnapshot?> FindAsync(string merchantId, CancellationToken cancellationToken);
}

/// <summary>What other modules may know about a merchant.</summary>
public sealed record MerchantSnapshot(Guid MerchantId, string Name, bool IsActive, string DefaultCurrency);
