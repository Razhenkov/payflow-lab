using System.Security.Cryptography;
using PayFlowLab.Application.Transactions.Abstractions;

namespace PayFlowLab.Infrastructure.AcquirerSimulator;

/// <summary>
/// Minimal, deterministic acquirer simulator. Never contacts a real network.
/// Replaced by configurable acquirer profiles and scenarios in Tasks 008/009.
/// </summary>
public sealed class BasicAcquirerSimulator : IAcquirerGateway
{
    public const string ApprovedCode = "00";
    public const string InsufficientFundsCode = "51";

    private readonly AcquirerSimulatorOptions _options;

    public BasicAcquirerSimulator(AcquirerSimulatorOptions options)
    {
        _options = options;
    }

    public Task<AuthorizationResponse> AuthorizeAsync(AuthorizationRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        cancellationToken.ThrowIfCancellationRequested();

        var response = _options.DeclineAboveAmount is { } limit && request.Amount > limit
            ? new AuthorizationResponse(false, InsufficientFundsCode, "Insufficient funds (simulated)", null)
            : new AuthorizationResponse(true, ApprovedCode, "Approved (simulated)", CreateAuthorizationCode(request.TransactionId));

        return Task.FromResult(response);
    }

    /// <summary>Six uppercase hex characters derived from the transaction ID, so results are reproducible.</summary>
    private static string CreateAuthorizationCode(Guid transactionId) =>
        Convert.ToHexString(SHA256.HashData(transactionId.ToByteArray()))[..6];
}
