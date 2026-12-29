using PayFlowLab.Application.Common;
using PayFlowLab.Application.Transactions;
using PayFlowLab.Application.Transactions.Abstractions;
using PayFlowLab.Application.Transactions.CreatePurchase;
using PayFlowLab.Domain.Common;
using PayFlowLab.Domain.Transactions;
using PayFlowLab.UnitTests.TestDoubles;

namespace PayFlowLab.UnitTests.Application.Transactions;

public class CreatePurchaseHandlerTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    private readonly FakeAcquirerGateway _gateway = new();
    private readonly FakeMerchantDirectory _merchants = new();
    private readonly InMemoryTransactionRepository _repository = new();
    private readonly FakeTimeProvider _time = new();
    private readonly CreatePurchaseHandler _handler;

    public CreatePurchaseHandlerTests()
    {
        var options = new TransactionProcessingOptions
        {
            AcquirerTimeoutSeconds = (int)Timeout.TotalSeconds,
            SimulatorBinPrefixes = [TestData.SimulatorBin]
        };

        _handler = new CreatePurchaseHandler(
            _repository, _gateway, _merchants, new CreatePurchaseValidator(options), options, _time);
    }

    /// <summary>A valid command. Without an explicit key, each call gets a fresh one (a new purchase).</summary>
    private static CreatePurchaseCommand Command(string? idempotencyKey = null, decimal amount = 25.50m) =>
        new("MERCH-001", "TERM-0001", amount, "eur", TestData.SimulatorPan, " ORDER-1 ",
            idempotencyKey ?? Guid.NewGuid().ToString());

    [Fact]
    public async Task Timestamps_AreTruncatedToMicroseconds()
    {
        // 1 µs + 7 ticks (700 ns) past the base time: the sub-microsecond part cannot be stored by PostgreSQL.
        var clock = new FakeTimeProvider(new DateTimeOffset(TestData.Now.AddTicks(17)));
        var options = new TransactionProcessingOptions
        {
            AcquirerTimeoutSeconds = (int)Timeout.TotalSeconds,
            SimulatorBinPrefixes = [TestData.SimulatorBin]
        };
        var handler = new CreatePurchaseHandler(
            _repository, _gateway, _merchants, new CreatePurchaseValidator(options), options, clock);

        var result = await handler.HandleAsync(Command(), CancellationToken.None);

        Assert.True(result.IsSuccess);
        var dto = result.Value.Transaction;
        var expected = TestData.Now.AddTicks(10);
        Assert.Equal(expected, dto.CreatedAtUtc);
        Assert.Equal(DateTimeKind.Utc, dto.CreatedAtUtc.Kind);
        Assert.Equal(expected, dto.CompletedAtUtc);
        Assert.All(dto.Events, e => Assert.Equal(expected, e.OccurredAtUtc));
    }

    [Fact]
    public async Task Approved_ReturnsApprovedTransactionAndPersistsIt()
    {
        var result = await _handler.HandleAsync(Command(), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.False(result.Value.WasReplayed);

        var dto = result.Value.Transaction;
        Assert.Equal(TransactionStatus.Approved, dto.Status);
        Assert.Equal(ProcessingOutcome.Completed, dto.ProcessingOutcome);
        Assert.Equal("00", dto.AcquirerResponse!.ResponseCode);
        Assert.Equal("ABC123", dto.AcquirerResponse.AuthorizationCode);
        Assert.Equal(25.50m, dto.Amount);
        Assert.Equal("EUR", dto.Currency);
        Assert.Equal("ORDER-1", dto.MerchantReference);
        Assert.Equal("999999******7893", dto.MaskedPan);
        Assert.True(dto.Simulated);
        Assert.Equal(TestData.Now, dto.CreatedAtUtc);
        Assert.Equal(
            [
                TransactionEventType.TransactionCreated,
                TransactionEventType.AuthorizationRequested,
                TransactionEventType.AcquirerResponseReceived,
                TransactionEventType.TransactionApproved
            ],
            dto.Events.Select(e => e.Type));

        var stored = await _repository.GetByIdAsync(dto.Id, CancellationToken.None);
        Assert.Equal(TransactionStatus.Approved, stored!.Status);
    }

    [Fact]
    public async Task Gateway_ReceivesMaskedPanOnly()
    {
        await _handler.HandleAsync(Command(), CancellationToken.None);

        var request = _gateway.LastRequest!;
        Assert.Equal("999999******7893", request.MaskedPan);
        Assert.Equal(25.50m, request.Amount);
        Assert.Equal("EUR", request.Currency);
    }

    [Fact]
    public async Task Declined_ReturnsDeclinedTransaction()
    {
        _gateway.Behavior = (_, _) => Task.FromResult(FakeAcquirerGateway.Decline());

        var result = await _handler.HandleAsync(Command(), CancellationToken.None);

        var dto = result.Value!.Transaction;
        Assert.Equal(TransactionStatus.Declined, dto.Status);
        Assert.Equal(ProcessingOutcome.Completed, dto.ProcessingOutcome);
        Assert.Equal("51", dto.AcquirerResponse!.ResponseCode);
        Assert.Null(dto.AcquirerResponse.AuthorizationCode);
    }

    [Fact]
    public async Task GatewayDoesNotRespond_TimesOutAfterConfiguredTimeout()
    {
        _gateway.Behavior = FakeAcquirerGateway.Hang;

        var handling = _handler.HandleAsync(Command(), CancellationToken.None);
        await _gateway.Called;

        _time.Advance(Timeout - TimeSpan.FromMilliseconds(1));
        Assert.False(handling.IsCompleted);

        _time.Advance(TimeSpan.FromMilliseconds(1));
        var result = await handling;

        var dto = result.Value!.Transaction;
        Assert.Equal(TransactionStatus.TimedOut, dto.Status);
        Assert.Equal(ProcessingOutcome.Timeout, dto.ProcessingOutcome);
        Assert.Null(dto.AcquirerResponse);
        Assert.Equal(TestData.Now + Timeout, dto.CompletedAtUtc);
    }

    [Fact]
    public async Task GatewayIgnoresCancellation_StillTimesOut()
    {
        var neverCompletes = new TaskCompletionSource<AuthorizationResponse>();
        _gateway.Behavior = (_, _) => neverCompletes.Task;

        var handling = _handler.HandleAsync(Command(), CancellationToken.None);
        await _gateway.Called;
        _time.Advance(Timeout);
        var result = await handling;

        Assert.Equal(TransactionStatus.TimedOut, result.Value!.Transaction.Status);
    }

    [Fact]
    public async Task CommunicationError_ReturnsFailedTransaction()
    {
        _gateway.Behavior = (_, _) => throw new AcquirerCommunicationException("Connection refused (simulated).");

        var result = await _handler.HandleAsync(Command(), CancellationToken.None);

        var dto = result.Value!.Transaction;
        Assert.Equal(TransactionStatus.Failed, dto.Status);
        Assert.Equal(ProcessingOutcome.CommunicationError, dto.ProcessingOutcome);
        Assert.Null(dto.AcquirerResponse);
        Assert.Contains("Connection refused (simulated).", dto.Events[^1].Description);
    }

    [Fact]
    public async Task UnexpectedGatewayError_MarksFailedAndRethrows()
    {
        Guid? transactionId = null;
        _gateway.Behavior = (request, _) =>
        {
            transactionId = request.TransactionId;
            throw new InvalidOperationException("Bug.");
        };

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _handler.HandleAsync(Command(), CancellationToken.None));

        var stored = await _repository.GetByIdAsync(transactionId!.Value, CancellationToken.None);
        Assert.Equal(TransactionStatus.Failed, stored!.Status);
    }

    [Fact]
    public async Task CallerCancels_MarksFailedAndRethrows()
    {
        _gateway.Behavior = FakeAcquirerGateway.Hang;
        using var cts = new CancellationTokenSource();

        var handling = _handler.HandleAsync(Command(), cts.Token);
        await _gateway.Called;
        var transactionId = _gateway.LastRequest!.TransactionId;
        await cts.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => handling);

        var stored = await _repository.GetByIdAsync(transactionId, CancellationToken.None);
        Assert.Equal(TransactionStatus.Failed, stored!.Status);
        Assert.Equal(ProcessingOutcome.CommunicationError, stored.ProcessingOutcome);
    }

    [Fact]
    public async Task InvalidCommand_ReturnsValidationErrorWithoutCallingGateway()
    {
        var result = await _handler.HandleAsync(
            Command() with { CardNumber = TestData.NonSimulatorPan }, CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Validation, result.Error.Type);
        Assert.Contains("cardNumber", result.Error.FieldErrors!.Keys);
        Assert.Equal(0, _gateway.CallCount);
    }

    [Fact]
    public async Task SameIdempotencyKeyAndPayload_ReturnsOriginalWithoutReprocessing()
    {
        var first = await _handler.HandleAsync(Command("key-1"), CancellationToken.None);
        var second = await _handler.HandleAsync(Command("key-1"), CancellationToken.None);

        Assert.True(second.IsSuccess);
        Assert.True(second.Value.WasReplayed);
        Assert.Equal(first.Value!.Transaction.Id, second.Value.Transaction.Id);
        Assert.Equal(1, _gateway.CallCount);
    }

    [Fact]
    public async Task SameIdempotencyKeyDifferentPayload_ReturnsConflict()
    {
        await _handler.HandleAsync(Command("key-1"), CancellationToken.None);

        var result = await _handler.HandleAsync(Command("key-1", amount: 99m), CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Conflict, result.Error.Type);
        Assert.Equal(1, _gateway.CallCount);
    }

    [Fact]
    public async Task SameIdempotencyKeyDifferentMerchant_IsIndependent()
    {
        await _handler.HandleAsync(Command("key-1"), CancellationToken.None);

        var result = await _handler.HandleAsync(Command("key-1") with { MerchantId = "MERCH-002" }, CancellationToken.None);

        Assert.False(result.Value!.WasReplayed);
        Assert.Equal(2, _gateway.CallCount);
    }

    [Fact]
    public async Task DifferentIdempotencyKeys_ProcessEachRequest()
    {
        var first = await _handler.HandleAsync(Command("key-1"), CancellationToken.None);
        var second = await _handler.HandleAsync(Command("key-2"), CancellationToken.None);

        Assert.NotEqual(first.Value!.Transaction.Id, second.Value!.Transaction.Id);
        Assert.Equal(2, _gateway.CallCount);
    }

    [Fact]
    public async Task MissingIdempotencyKey_IsRejectedWithoutContactingAcquirer()
    {
        var result = await _handler.HandleAsync(Command() with { IdempotencyKey = null }, CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Validation, result.Error!.Type);
        Assert.Equal(0, _gateway.CallCount);
    }

    [Fact]
    public async Task UnknownMerchant_IsUnprocessableAndNothingIsCreated()
    {
        _merchants.TreatUnknownAsActive = false;

        var result = await _handler.HandleAsync(Command(), CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Unprocessable, result.Error!.Type);
        Assert.Equal("merchant_not_found", result.Error.Code);
        Assert.Equal(["Merchant 'MERCH-001' does not exist."], result.Error.FieldErrors!["merchantId"]);
        Assert.Equal(0, _gateway.CallCount);
        Assert.Empty(_repository.All);
    }

    [Fact]
    public async Task SuspendedMerchant_IsUnprocessableAndNothingIsCreated()
    {
        _merchants.Add("MERCH-001", isActive: false);

        var result = await _handler.HandleAsync(Command(), CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Unprocessable, result.Error!.Type);
        Assert.Equal("merchant_suspended", result.Error.Code);
        Assert.Equal(["Merchant 'MERCH-001' is suspended."], result.Error.FieldErrors!["merchantId"]);
        Assert.Equal(0, _gateway.CallCount);
        Assert.Empty(_repository.All);
    }

    [Fact]
    public async Task ActiveMerchant_IsProcessedNormally()
    {
        _merchants.TreatUnknownAsActive = false;
        _merchants.Add("MERCH-001", isActive: true);

        var result = await _handler.HandleAsync(Command(), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(TransactionStatus.Approved, result.Value.Transaction.Status);
    }

    [Fact]
    public async Task Replay_AfterMerchantWasSuspended_ReturnsTheOriginalTransaction()
    {
        var original = await _handler.HandleAsync(Command("key-1"), CancellationToken.None);
        _merchants.Add("MERCH-001", isActive: false);

        var replay = await _handler.HandleAsync(Command("key-1"), CancellationToken.None);

        Assert.True(replay.IsSuccess);
        Assert.True(replay.Value.WasReplayed);
        Assert.Equal(original.Value!.Transaction.Id, replay.Value.Transaction.Id);
        Assert.Equal(1, _gateway.CallCount);
    }

    [Fact]
    public async Task ReusedKeyWithDifferentPayload_AfterMerchantWasSuspended_IsAConflict()
    {
        await _handler.HandleAsync(Command("key-1"), CancellationToken.None);
        _merchants.Add("MERCH-001", isActive: false);

        var result = await _handler.HandleAsync(Command("key-1", amount: 99m), CancellationToken.None);

        Assert.Equal(ErrorType.Conflict, result.Error!.Type);
    }

    [Fact]
    public async Task NewKey_AfterMerchantWasSuspended_IsUnprocessable()
    {
        await _handler.HandleAsync(Command("key-1"), CancellationToken.None);
        _merchants.Add("MERCH-001", isActive: false);

        var result = await _handler.HandleAsync(Command("key-2"), CancellationToken.None);

        Assert.Equal(ErrorType.Unprocessable, result.Error!.Type);
        Assert.Equal(1, _gateway.CallCount);
    }
}
