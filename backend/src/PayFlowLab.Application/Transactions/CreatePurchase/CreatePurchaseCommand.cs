namespace PayFlowLab.Application.Transactions.CreatePurchase;

/// <summary>
/// Request to create and process a simulated purchase. Fields are nullable so that missing values
/// are reported by the validator rather than by model binding.
/// </summary>
public sealed record CreatePurchaseCommand(
    string? MerchantId,
    string? TerminalId,
    decimal? Amount,
    string? Currency,
    string? CardNumber,
    string? MerchantReference,
    string? IdempotencyKey)
{
    // Never let the card number reach logs through the compiler-generated ToString().
    public override string ToString() =>
        $"{nameof(CreatePurchaseCommand)} {{ MerchantId = {MerchantId}, TerminalId = {TerminalId}, " +
        $"Amount = {Amount}, Currency = {Currency}, CardNumber = [REDACTED], " +
        $"MerchantReference = {MerchantReference}, IdempotencyKey = {IdempotencyKey} }}";
}
