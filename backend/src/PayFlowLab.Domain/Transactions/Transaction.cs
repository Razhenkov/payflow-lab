using PayFlowLab.Domain.Common;

namespace PayFlowLab.Domain.Transactions;

/// <summary>
/// A simulated payment transaction. Business status, technical processing outcome
/// and acquirer response are tracked separately.
/// </summary>
public sealed class Transaction
{
    private static readonly IReadOnlyDictionary<TransactionStatus, TransactionStatus[]> AllowedTransitions =
        new Dictionary<TransactionStatus, TransactionStatus[]>
        {
            [TransactionStatus.Pending] =
            [
                TransactionStatus.Approved,
                TransactionStatus.Declined,
                TransactionStatus.Failed,
                TransactionStatus.TimedOut
            ],
            [TransactionStatus.Approved] = [],
            [TransactionStatus.Declined] = [],
            [TransactionStatus.Failed] = [],
            [TransactionStatus.TimedOut] = []
        };

    private readonly List<TransactionEvent> _events = [];
    private bool _authorizationRequested;

    public Guid Id { get; }
    public TransactionType Type { get; }
    public TransactionStatus Status { get; private set; }
    public ProcessingOutcome ProcessingOutcome { get; private set; }
    public Money Amount { get; }
    public string MerchantId { get; }
    public string TerminalId { get; }
    public MaskedPan MaskedPan { get; }
    public string? MerchantReference { get; }
    public string? IdempotencyKey { get; }
    public string RequestFingerprint { get; }
    public AcquirerResponse? AcquirerResponse { get; private set; }
    public DateTime CreatedAtUtc { get; }
    public DateTime? CompletedAtUtc { get; private set; }

    /// <summary>Events in sequence order. Returns a snapshot that later changes do not affect.</summary>
    public IReadOnlyList<TransactionEvent> Events => _events.OrderBy(e => e.Sequence).ToArray();

    /// <summary>For persistence frameworks only; state is restored from storage.</summary>
    private Transaction()
    {
        Amount = null!;
        MerchantId = null!;
        TerminalId = null!;
        MaskedPan = null!;
        RequestFingerprint = null!;
    }

    private Transaction(
        Guid id,
        TransactionType type,
        Money amount,
        string merchantId,
        string terminalId,
        MaskedPan maskedPan,
        string? merchantReference,
        string? idempotencyKey,
        string requestFingerprint,
        DateTime createdAtUtc)
    {
        Id = id;
        Type = type;
        Status = TransactionStatus.Pending;
        ProcessingOutcome = ProcessingOutcome.NotProcessed;
        Amount = amount;
        MerchantId = merchantId;
        TerminalId = terminalId;
        MaskedPan = maskedPan;
        MerchantReference = merchantReference;
        IdempotencyKey = idempotencyKey;
        RequestFingerprint = requestFingerprint;
        CreatedAtUtc = createdAtUtc;
    }

    public static Transaction CreatePurchase(
        string merchantId,
        string terminalId,
        Money amount,
        MaskedPan maskedPan,
        string? merchantReference,
        string? idempotencyKey,
        string requestFingerprint,
        DateTime nowUtc)
    {
        EnsureUtc(nowUtc);
        ArgumentNullException.ThrowIfNull(amount);
        ArgumentNullException.ThrowIfNull(maskedPan);
        EnsureNotBlank(merchantId, "Merchant ID");
        EnsureNotBlank(terminalId, "Terminal ID");
        EnsureNotBlank(requestFingerprint, "Request fingerprint");

        var transaction = new Transaction(
            Guid.CreateVersion7(new DateTimeOffset(nowUtc)),
            TransactionType.Purchase,
            amount,
            merchantId,
            terminalId,
            maskedPan,
            string.IsNullOrWhiteSpace(merchantReference) ? null : merchantReference,
            string.IsNullOrEmpty(idempotencyKey) ? null : idempotencyKey,
            requestFingerprint,
            nowUtc);

        transaction.AddEvent(TransactionEventType.TransactionCreated, nowUtc,
            $"Simulated purchase created for {amount}.");

        return transaction;
    }

    public void MarkAuthorizationRequested(DateTime nowUtc)
    {
        EnsureUtc(nowUtc);
        EnsurePending("request authorization");

        if (_authorizationRequested)
        {
            throw new InvalidTransactionStateException("Authorization has already been requested.");
        }

        _authorizationRequested = true;
        AddEvent(TransactionEventType.AuthorizationRequested, nowUtc,
            "Simulated authorization request sent to acquirer.");
    }

    public void ApplyAcquirerResponse(AcquirerResponse response, bool approved, DateTime nowUtc)
    {
        ArgumentNullException.ThrowIfNull(response);
        EnsureUtc(nowUtc);
        EnsureAuthorizationRequested();

        var target = approved ? TransactionStatus.Approved : TransactionStatus.Declined;
        TransitionTo(target, ProcessingOutcome.Completed, nowUtc);
        AcquirerResponse = response;

        AddEvent(TransactionEventType.AcquirerResponseReceived, nowUtc,
            $"Acquirer responded with code {response.ResponseCode}: {response.Message}");
        AddEvent(
            approved ? TransactionEventType.TransactionApproved : TransactionEventType.TransactionDeclined,
            nowUtc,
            approved ? "Transaction approved (simulated)." : "Transaction declined (simulated).");
    }

    public void MarkTimedOut(DateTime nowUtc)
    {
        EnsureUtc(nowUtc);
        EnsureAuthorizationRequested();

        TransitionTo(TransactionStatus.TimedOut, ProcessingOutcome.Timeout, nowUtc);
        AddEvent(TransactionEventType.TransactionTimedOut, nowUtc,
            "Acquirer did not respond within the configured timeout.");
    }

    public void MarkFailed(string reason, DateTime nowUtc)
    {
        EnsureUtc(nowUtc);
        EnsureNotBlank(reason, "Failure reason");

        TransitionTo(TransactionStatus.Failed, ProcessingOutcome.CommunicationError, nowUtc);
        AddEvent(TransactionEventType.TransactionFailed, nowUtc, reason);
    }

    private void TransitionTo(TransactionStatus target, ProcessingOutcome outcome, DateTime nowUtc)
    {
        if (!AllowedTransitions[Status].Contains(target))
        {
            throw InvalidTransactionStateException.ForTransition(Status, target);
        }

        Status = target;
        ProcessingOutcome = outcome;
        CompletedAtUtc = nowUtc;
    }

    private void AddEvent(TransactionEventType type, DateTime occurredAtUtc, string description)
    {
        _events.Add(new TransactionEvent(_events.Count + 1, type, occurredAtUtc, description));
    }

    private void EnsurePending(string action)
    {
        if (Status != TransactionStatus.Pending)
        {
            throw new InvalidTransactionStateException(
                $"Cannot {action}: transaction is {Status}, expected {TransactionStatus.Pending}.");
        }
    }

    private void EnsureAuthorizationRequested()
    {
        if (!_authorizationRequested)
        {
            throw new InvalidTransactionStateException("Authorization has not been requested.");
        }
    }

    private static void EnsureUtc(DateTime value)
    {
        if (value.Kind != DateTimeKind.Utc)
        {
            throw new DomainException("Timestamps must be in UTC.");
        }
    }

    private static void EnsureNotBlank(string? value, string name)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new DomainException($"{name} is required.");
        }
    }
}
