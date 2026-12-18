using System.ComponentModel;
using PayFlowLab.Application.Transactions.CreatePurchase;

namespace PayFlowLab.Api.Endpoints.Contracts;

/// <summary>
/// Request body for creating a simulated purchase. Fields are nullable so that missing values are
/// reported as validation errors instead of binding failures.
/// </summary>
public sealed record CreatePurchaseRequest(
    [property: Description("Merchant identifier (1-36 chars, e.g. a GUID: letters, digits, '-', '_').")]
    string? MerchantId,
    [property: Description("Terminal identifier (1-36 chars, e.g. a GUID: letters, digits, '-', '_').")]
    string? TerminalId,
    [property: Description("Amount, greater than 0, at most 2 decimal places.")]
    decimal? Amount,
    [property: Description("ISO 4217 currency code: EUR, USD or GBP.")]
    string? Currency,
    [property: Description("Simulated test card number only (simulator BIN range, Luhn-valid). Never a real card. Only the masked form is stored.")]
    string? CardNumber,
    [property: Description("Optional merchant reference, up to 64 chars.")]
    string? MerchantReference)
{
    public CreatePurchaseCommand ToCommand(string? idempotencyKey) =>
        new(MerchantId, TerminalId, Amount, Currency, CardNumber, MerchantReference, idempotencyKey);

    // Never let the card number reach logs through the compiler-generated ToString().
    public override string ToString() =>
        $"{nameof(CreatePurchaseRequest)} {{ MerchantId = {MerchantId}, TerminalId = {TerminalId}, " +
        $"Amount = {Amount}, Currency = {Currency}, CardNumber = [REDACTED], MerchantReference = {MerchantReference} }}";
}
