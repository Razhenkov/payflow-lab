using PayFlowLab.Domain.Transactions;

namespace PayFlowLab.Application.Transactions;

/// <summary>
/// A simulated transaction as shown in lists: no processing events and no acquirer details beyond
/// the response code. Use <see cref="TransactionDto"/> for the full view.
/// </summary>
public sealed record TransactionSummaryDto(
    Guid Id,
    TransactionType Type,
    TransactionStatus Status,
    ProcessingOutcome ProcessingOutcome,
    decimal Amount,
    string Currency,
    string MerchantId,
    string TerminalId,
    string MaskedPan,
    string? MerchantReference,
    string? AcquirerResponseCode,
    DateTime CreatedAtUtc,
    DateTime? CompletedAtUtc)
{
    /// <summary>Always true: PayFlow Lab only simulates payments; no money moves.</summary>
    public bool Simulated => true;
}
