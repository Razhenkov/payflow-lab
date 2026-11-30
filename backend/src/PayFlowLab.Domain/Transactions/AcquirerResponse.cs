using PayFlowLab.Domain.Common;

namespace PayFlowLab.Domain.Transactions;

/// <summary>
/// Response returned by the (simulated) acquirer for an authorization request.
/// </summary>
public sealed record AcquirerResponse
{
    public string ResponseCode { get; }
    public string Message { get; }
    public string? AuthorizationCode { get; }

    public AcquirerResponse(string responseCode, string message, string? authorizationCode)
    {
        if (string.IsNullOrWhiteSpace(responseCode))
        {
            throw new DomainException("Acquirer response code is required.");
        }

        ResponseCode = responseCode;
        Message = message ?? string.Empty;
        AuthorizationCode = string.IsNullOrWhiteSpace(authorizationCode) ? null : authorizationCode;
    }
}
