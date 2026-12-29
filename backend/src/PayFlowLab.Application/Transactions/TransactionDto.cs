using PayFlowLab.Domain.Common;
using PayFlowLab.Domain.Transactions;

namespace PayFlowLab.Application.Transactions;

public sealed record TransactionDto(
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
    AcquirerResponseDto? AcquirerResponse,
    DateTime CreatedAtUtc,
    DateTime? CompletedAtUtc,
    IReadOnlyList<TransactionEventDto> Events)
{
    /// <summary>Always true: PayFlow Lab only simulates payments; no money moves.</summary>
    public bool Simulated => true;

    public static TransactionDto FromDomain(Transaction transaction) => new(
        transaction.Id,
        transaction.Type,
        transaction.Status,
        transaction.ProcessingOutcome,
        transaction.Amount.Amount,
        transaction.Amount.Currency.Code,
        transaction.MerchantId,
        transaction.TerminalId,
        transaction.MaskedPan.Value,
        transaction.MerchantReference,
        transaction.AcquirerResponse is { } response
            ? new AcquirerResponseDto(response.ResponseCode, response.Message, response.AuthorizationCode)
            : null,
        transaction.CreatedAtUtc,
        transaction.CompletedAtUtc,
        transaction.Events
            .Select(e => new TransactionEventDto(e.Type, e.OccurredAtUtc, e.Description))
            .ToArray());
}

public sealed record AcquirerResponseDto(string ResponseCode, string Message, string? AuthorizationCode);

public sealed record TransactionEventDto(TransactionEventType Type, DateTime OccurredAtUtc, string Description);
