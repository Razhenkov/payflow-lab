using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using PayFlowLab.Application.Common;
using PayFlowLab.Application.Transactions.Abstractions;
using PayFlowLab.Domain.Transactions;

namespace PayFlowLab.Application.Transactions.CreatePurchase;

public interface ICreatePurchaseHandler
{
    Task<Result<CreatePurchaseResult>> HandleAsync(CreatePurchaseCommand command, CancellationToken cancellationToken);
}

/// <summary>
/// Creates a simulated purchase, sends it to the acquirer gateway and records the outcome.
/// </summary>
public sealed class CreatePurchaseHandler : ICreatePurchaseHandler
{
    private readonly ITransactionRepository _repository;
    private readonly IAcquirerGateway _gateway;
    private readonly CreatePurchaseValidator _validator;
    private readonly TransactionProcessingOptions _options;
    private readonly TimeProvider _timeProvider;

    public CreatePurchaseHandler(
        ITransactionRepository repository,
        IAcquirerGateway gateway,
        CreatePurchaseValidator validator,
        TransactionProcessingOptions options,
        TimeProvider timeProvider)
    {
        _repository = repository;
        _gateway = gateway;
        _validator = validator;
        _options = options;
        _timeProvider = timeProvider;
    }

    public async Task<Result<CreatePurchaseResult>> HandleAsync(
        CreatePurchaseCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var errors = _validator.Validate(command);
        if (errors.Count > 0)
        {
            return Error.Validation(errors);
        }

        // Values below are guaranteed non-null and valid by the validator.
        var money = Money.Create(command.Amount!.Value, Currency.Create(command.Currency!));
        var maskedPan = MaskedPan.FromPan(command.CardNumber!);
        var merchantReference = string.IsNullOrWhiteSpace(command.MerchantReference)
            ? null
            : command.MerchantReference.Trim();
        var fingerprint = ComputeFingerprint(
            command.MerchantId!, command.TerminalId!, money, maskedPan, merchantReference);

        var transaction = Transaction.CreatePurchase(
            command.MerchantId!,
            command.TerminalId!,
            money,
            maskedPan,
            merchantReference,
            command.IdempotencyKey,
            fingerprint,
            UtcNow());

        var existing = await _repository.AddOrGetExistingAsync(transaction, cancellationToken);
        if (existing is not null)
        {
            if (existing.RequestFingerprint != fingerprint)
            {
                return Error.Conflict(
                    "idempotency_key_conflict",
                    "The idempotency key has already been used with a different request.");
            }

            return new CreatePurchaseResult(TransactionDto.FromDomain(existing), WasReplayed: true);
        }

        await AuthorizeAsync(transaction, cancellationToken);

        return new CreatePurchaseResult(TransactionDto.FromDomain(transaction), WasReplayed: false);
    }

    private async Task AuthorizeAsync(Transaction transaction, CancellationToken cancellationToken)
    {
        transaction.MarkAuthorizationRequested(UtcNow());

        var request = new AuthorizationRequest(
            transaction.Id,
            transaction.MerchantId,
            transaction.TerminalId,
            transaction.Amount.Amount,
            transaction.Amount.Currency.Code,
            transaction.MaskedPan.Value);

        using var timeoutCts = new CancellationTokenSource(_options.AcquirerTimeout, _timeProvider);
        using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeoutCts.Token);

        try
        {
            // WaitAsync enforces the timeout even if a gateway ignores its token.
            var response = await _gateway
                .AuthorizeAsync(request, linkedCts.Token)
                .WaitAsync(linkedCts.Token);

            transaction.ApplyAcquirerResponse(
                new AcquirerResponse(response.ResponseCode, response.Message, response.AuthorizationCode),
                response.Approved,
                UtcNow());
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // The caller gave up. Never leave the transaction Pending.
            transaction.MarkFailed("Processing was cancelled before the acquirer responded.", UtcNow());
            await _repository.UpdateAsync(transaction, CancellationToken.None);
            throw;
        }
        catch (OperationCanceledException) when (timeoutCts.IsCancellationRequested)
        {
            transaction.MarkTimedOut(UtcNow());
        }
        catch (AcquirerCommunicationException ex)
        {
            transaction.MarkFailed($"Acquirer communication failed: {ex.Message}", UtcNow());
        }
        catch (Exception ex)
        {
            // Unexpected: record the failure, then surface it so it is logged and returned as a 500.
            transaction.MarkFailed($"Unexpected acquirer error ({ex.GetType().Name}).", UtcNow());
            await _repository.UpdateAsync(transaction, CancellationToken.None);
            throw;
        }

        // Processing has finished; persist the outcome even if the caller cancels now.
        await _repository.UpdateAsync(transaction, CancellationToken.None);
    }

    /// <summary>
    /// Current UTC time truncated to whole microseconds, the precision PostgreSQL stores, so the
    /// response to the original request matches what is later read back.
    /// </summary>
    private DateTime UtcNow()
    {
        var now = _timeProvider.GetUtcNow().UtcDateTime;
        return new DateTime(now.Ticks - (now.Ticks % TimeSpan.TicksPerMicrosecond), DateTimeKind.Utc);
    }

    /// <summary>
    /// Hash of the request fields that identify an idempotent request. Uses the masked PAN only.
    /// </summary>
    private static string ComputeFingerprint(
        string merchantId,
        string terminalId,
        Money money,
        MaskedPan maskedPan,
        string? merchantReference)
    {
        var canonical = string.Join('|',
            merchantId,
            terminalId,
            money.Amount.ToString("0.00", CultureInfo.InvariantCulture),
            money.Currency.Code,
            maskedPan.Value,
            merchantReference ?? string.Empty);

        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(canonical)));
    }
}
