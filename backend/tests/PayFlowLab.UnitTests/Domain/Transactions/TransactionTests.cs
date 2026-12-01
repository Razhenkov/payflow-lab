using PayFlowLab.Domain.Common;
using PayFlowLab.Domain.Transactions;

namespace PayFlowLab.UnitTests.Domain.Transactions;

public class TransactionTests
{
    private static readonly DateTime Now = TestData.Now;
    private static readonly AcquirerResponse ApprovedResponse = new("00", "Approved (simulated)", "ABC123");
    private static readonly AcquirerResponse DeclinedResponse = new("51", "Insufficient funds (simulated)", null);

    private static Transaction CreatePending(string? idempotencyKey = null) =>
        Transaction.CreatePurchase(
            "MERCH-001",
            "TERM-0001",
            Money.Create(25.50m, Currency.Create("EUR")),
            MaskedPan.FromPan(TestData.SimulatorPan),
            "ORDER-1",
            idempotencyKey,
            "fingerprint",
            Now);

    private static Transaction CreateAwaitingResponse()
    {
        var transaction = CreatePending();
        transaction.MarkAuthorizationRequested(Now.AddSeconds(1));
        return transaction;
    }

    [Fact]
    public void CreatePurchase_StartsPendingWithCreatedEvent()
    {
        var transaction = CreatePending("key-1");

        Assert.NotEqual(Guid.Empty, transaction.Id);
        Assert.Equal(TransactionType.Purchase, transaction.Type);
        Assert.Equal(TransactionStatus.Pending, transaction.Status);
        Assert.Equal(ProcessingOutcome.NotProcessed, transaction.ProcessingOutcome);
        Assert.Null(transaction.AcquirerResponse);
        Assert.Null(transaction.CompletedAtUtc);
        Assert.Equal(Now, transaction.CreatedAtUtc);
        Assert.Equal("key-1", transaction.IdempotencyKey);
        Assert.Equal("999999******7893", transaction.MaskedPan.Value);

        var evt = Assert.Single(transaction.Events);
        Assert.Equal(TransactionEventType.TransactionCreated, evt.Type);
        Assert.Equal(Now, evt.OccurredAtUtc);
    }

    [Fact]
    public void CreatePurchase_WithNonUtcTimestamp_Throws()
    {
        Assert.Throws<DomainException>(() => Transaction.CreatePurchase(
            "MERCH-001", "TERM-0001",
            Money.Create(1m, Currency.Create("EUR")),
            MaskedPan.FromPan(TestData.SimulatorPan),
            null, null, "fp",
            DateTime.SpecifyKind(Now, DateTimeKind.Local)));
    }

    [Theory]
    [InlineData("", "TERM-0001", "fp")]
    [InlineData("MERCH-001", " ", "fp")]
    [InlineData("MERCH-001", "TERM-0001", "")]
    public void CreatePurchase_WithMissingRequiredValues_Throws(string merchantId, string terminalId, string fingerprint)
    {
        Assert.Throws<DomainException>(() => Transaction.CreatePurchase(
            merchantId, terminalId,
            Money.Create(1m, Currency.Create("EUR")),
            MaskedPan.FromPan(TestData.SimulatorPan),
            null, null, fingerprint, Now));
    }

    [Fact]
    public void ApplyAcquirerResponse_Approved_SetsApprovedCompleted()
    {
        var transaction = CreateAwaitingResponse();
        var completedAt = Now.AddSeconds(2);

        transaction.ApplyAcquirerResponse(ApprovedResponse, approved: true, completedAt);

        Assert.Equal(TransactionStatus.Approved, transaction.Status);
        Assert.Equal(ProcessingOutcome.Completed, transaction.ProcessingOutcome);
        Assert.Equal(ApprovedResponse, transaction.AcquirerResponse);
        Assert.Equal(completedAt, transaction.CompletedAtUtc);
        Assert.Equal(
            [
                TransactionEventType.TransactionCreated,
                TransactionEventType.AuthorizationRequested,
                TransactionEventType.AcquirerResponseReceived,
                TransactionEventType.TransactionApproved
            ],
            transaction.Events.Select(e => e.Type));
    }

    [Fact]
    public void ApplyAcquirerResponse_Declined_SetsDeclinedCompleted()
    {
        var transaction = CreateAwaitingResponse();

        transaction.ApplyAcquirerResponse(DeclinedResponse, approved: false, Now.AddSeconds(2));

        Assert.Equal(TransactionStatus.Declined, transaction.Status);
        Assert.Equal(ProcessingOutcome.Completed, transaction.ProcessingOutcome);
        Assert.Equal("51", transaction.AcquirerResponse!.ResponseCode);
        Assert.Equal(TransactionEventType.TransactionDeclined, transaction.Events[^1].Type);
    }

    [Fact]
    public void MarkTimedOut_SetsTimedOutWithoutAcquirerResponse()
    {
        var transaction = CreateAwaitingResponse();

        transaction.MarkTimedOut(Now.AddSeconds(10));

        Assert.Equal(TransactionStatus.TimedOut, transaction.Status);
        Assert.Equal(ProcessingOutcome.Timeout, transaction.ProcessingOutcome);
        Assert.Null(transaction.AcquirerResponse);
        Assert.Equal(TransactionEventType.TransactionTimedOut, transaction.Events[^1].Type);
        Assert.DoesNotContain(transaction.Events, e => e.Type == TransactionEventType.AcquirerResponseReceived);
    }

    [Fact]
    public void MarkFailed_SetsFailedCommunicationError()
    {
        var transaction = CreateAwaitingResponse();

        transaction.MarkFailed("Acquirer unreachable.", Now.AddSeconds(1));

        Assert.Equal(TransactionStatus.Failed, transaction.Status);
        Assert.Equal(ProcessingOutcome.CommunicationError, transaction.ProcessingOutcome);
        Assert.Equal("Acquirer unreachable.", transaction.Events[^1].Description);
    }

    [Fact]
    public void ApplyAcquirerResponse_BeforeAuthorizationRequested_Throws()
    {
        var transaction = CreatePending();

        Assert.Throws<InvalidTransactionStateException>(
            () => transaction.ApplyAcquirerResponse(ApprovedResponse, true, Now));
    }

    [Fact]
    public void MarkTimedOut_BeforeAuthorizationRequested_Throws()
    {
        var transaction = CreatePending();

        Assert.Throws<InvalidTransactionStateException>(() => transaction.MarkTimedOut(Now));
    }

    [Fact]
    public void MarkAuthorizationRequested_Twice_Throws()
    {
        var transaction = CreateAwaitingResponse();

        Assert.Throws<InvalidTransactionStateException>(() => transaction.MarkAuthorizationRequested(Now));
    }

    public static TheoryData<string, string> TerminalTransitions()
    {
        var data = new TheoryData<string, string>();
        string[] terminal = ["Approved", "Declined", "TimedOut", "Failed"];
        string[] actions = ["Approve", "Decline", "TimeOut", "Fail"];
        foreach (var from in terminal)
        {
            foreach (var action in actions)
            {
                data.Add(from, action);
            }
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(TerminalTransitions))]
    public void FinalStatus_CannotTransitionAgain(string from, string action)
    {
        var transaction = CreateAwaitingResponse();
        Apply(transaction, from switch
        {
            "Approved" => "Approve",
            "Declined" => "Decline",
            "TimedOut" => "TimeOut",
            _ => "Fail"
        });
        var statusBefore = transaction.Status;
        var eventsBefore = transaction.Events.Count;

        Assert.Throws<InvalidTransactionStateException>(() => Apply(transaction, action));

        Assert.Equal(statusBefore, transaction.Status);
        Assert.Equal(eventsBefore, transaction.Events.Count);
    }

    [Fact]
    public void MarkAuthorizationRequested_AfterFinalStatus_Throws()
    {
        var transaction = CreatePending();
        transaction.MarkFailed("Cancelled.", Now);

        Assert.Throws<InvalidTransactionStateException>(() => transaction.MarkAuthorizationRequested(Now));
    }

    [Fact]
    public void Events_ReturnsStableSnapshot()
    {
        var transaction = CreateAwaitingResponse();
        var snapshot = transaction.Events;

        transaction.ApplyAcquirerResponse(ApprovedResponse, true, Now);

        Assert.Equal(2, snapshot.Count);
        Assert.Equal(4, transaction.Events.Count);
    }

    [Fact]
    public void Events_HaveConsecutiveOneBasedSequence()
    {
        var transaction = CreateAwaitingResponse();
        transaction.ApplyAcquirerResponse(DeclinedResponse, false, Now.AddSeconds(2));

        Assert.Equal([1, 2, 3, 4], transaction.Events.Select(e => e.Sequence));
    }

    private static void Apply(Transaction transaction, string action)
    {
        var at = Now.AddSeconds(5);
        switch (action)
        {
            case "Approve": transaction.ApplyAcquirerResponse(ApprovedResponse, true, at); break;
            case "Decline": transaction.ApplyAcquirerResponse(DeclinedResponse, false, at); break;
            case "TimeOut": transaction.MarkTimedOut(at); break;
            case "Fail": transaction.MarkFailed("Failure.", at); break;
            default: throw new ArgumentOutOfRangeException(nameof(action));
        }
    }
}
