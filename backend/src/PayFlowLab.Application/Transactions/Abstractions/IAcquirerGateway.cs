namespace PayFlowLab.Application.Transactions.Abstractions;

/// <summary>
/// Application-facing boundary between the transaction engine and an acquirer implementation
/// (in PayFlow Lab, always a simulator).
/// </summary>
public interface IAcquirerGateway
{
    /// <summary>
    /// Requests authorization. Implementations throw <see cref="AcquirerCommunicationException"/>
    /// for transport-level failures and must honour <paramref name="cancellationToken"/>.
    /// </summary>
    Task<AuthorizationResponse> AuthorizeAsync(AuthorizationRequest request, CancellationToken cancellationToken);
}

/// <summary>
/// Authorization request sent to the acquirer. Carries only the masked PAN; the full card number
/// never crosses this boundary.
/// </summary>
public sealed record AuthorizationRequest(
    Guid TransactionId,
    string MerchantId,
    string TerminalId,
    decimal Amount,
    string Currency,
    string MaskedPan);

public sealed record AuthorizationResponse(
    bool Approved,
    string ResponseCode,
    string Message,
    string? AuthorizationCode);

/// <summary>
/// Thrown by gateway implementations when the acquirer cannot be reached or the exchange fails.
/// </summary>
public sealed class AcquirerCommunicationException : Exception
{
    public AcquirerCommunicationException(string message, Exception? innerException = null)
        : base(message, innerException)
    {
    }
}
