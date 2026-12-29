using System.Buffers.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace PayFlowLab.Application.Merchants.ListMerchants;

/// <summary>
/// Position after the last merchant of a page (its creation time and ID; the list is always newest first).
/// Encoded as an opaque, versioned base64url token. Not signed: a modified token only changes where the
/// (still filtered) list continues.
/// </summary>
public sealed record MerchantListCursor(DateTime CreatedAtUtc, Guid MerchantId)
{
    private const int CurrentVersion = 1;
    private const int MaxEncodedLength = 256;

    public static MerchantListCursor After(MerchantDto lastItem)
    {
        ArgumentNullException.ThrowIfNull(lastItem);
        return new MerchantListCursor(lastItem.CreatedAtUtc, lastItem.MerchantId);
    }

    public string Encode() =>
        Base64Url.EncodeToString(JsonSerializer.SerializeToUtf8Bytes(
            new Payload(CurrentVersion, CreatedAtUtc, MerchantId)));

    public static bool TryDecode(string token, out MerchantListCursor? cursor)
    {
        cursor = null;

        if (string.IsNullOrEmpty(token) || token.Length > MaxEncodedLength || !Base64Url.IsValid(token))
        {
            return false;
        }

        Payload? payload;
        try
        {
            payload = JsonSerializer.Deserialize<Payload>(Base64Url.DecodeFromChars(token));
        }
        catch (JsonException)
        {
            return false;
        }

        if (payload is not { Version: CurrentVersion }
            || payload.CreatedAtUtc.Kind != DateTimeKind.Utc
            || payload.MerchantId == Guid.Empty)
        {
            return false;
        }

        cursor = new MerchantListCursor(payload.CreatedAtUtc, payload.MerchantId);
        return true;
    }

    internal sealed record Payload(
        [property: JsonPropertyName("v")] int Version,
        [property: JsonPropertyName("c")] DateTime CreatedAtUtc,
        [property: JsonPropertyName("i")] Guid MerchantId);
}
