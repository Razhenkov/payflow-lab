using System.Buffers.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace PayFlowLab.Application.Transactions.ListTransactions;

/// <summary>
/// Position after the last item of a page: the sort it was issued for and that item's sort values and ID.
/// Encoded as an opaque base64url token. It is not signed: a modified token only changes where the
/// (still filtered) list continues, so it carries no security meaning.
/// </summary>
public sealed record TransactionListCursor(
    TransactionSortField SortBy,
    SortDirection SortDirection,
    DateTime CreatedAtUtc,
    decimal Amount,
    Guid Id)
{
    private const int CurrentVersion = 1;
    private const int MaxEncodedLength = 512;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        Converters = { new JsonStringEnumConverter(allowIntegerValues: false) }
    };

    public static TransactionListCursor After(
        TransactionSummaryDto lastItem, TransactionSortField sortBy, SortDirection sortDirection) =>
        new(sortBy, sortDirection, lastItem.CreatedAtUtc, lastItem.Amount, lastItem.Id);

    public string Encode()
    {
        var payload = new Payload(CurrentVersion, SortBy, SortDirection, CreatedAtUtc, Amount, Id);
        return Base64Url.EncodeToString(JsonSerializer.SerializeToUtf8Bytes(payload, JsonOptions));
    }

    public static bool TryDecode(string token, out TransactionListCursor? cursor)
    {
        cursor = null;

        if (string.IsNullOrEmpty(token) || token.Length > MaxEncodedLength || !Base64Url.IsValid(token))
        {
            return false;
        }

        Payload? payload;
        try
        {
            payload = JsonSerializer.Deserialize<Payload>(Base64Url.DecodeFromChars(token), JsonOptions);
        }
        catch (JsonException)
        {
            return false;
        }

        if (payload is not { Version: CurrentVersion }
            || !Enum.IsDefined(payload.SortBy)
            || !Enum.IsDefined(payload.SortDirection)
            || payload.CreatedAtUtc.Kind != DateTimeKind.Utc
            || payload.Id == Guid.Empty)
        {
            return false;
        }

        cursor = new TransactionListCursor(
            payload.SortBy, payload.SortDirection, payload.CreatedAtUtc, payload.Amount, payload.Id);
        return true;
    }

    internal sealed record Payload(
        [property: JsonPropertyName("v")] int Version,
        [property: JsonPropertyName("s")] TransactionSortField SortBy,
        [property: JsonPropertyName("d")] SortDirection SortDirection,
        [property: JsonPropertyName("c")] DateTime CreatedAtUtc,
        [property: JsonPropertyName("a")] decimal Amount,
        [property: JsonPropertyName("i")] Guid Id);
}
