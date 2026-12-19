using System.Buffers.Text;
using System.Text;
using PayFlowLab.Application.Transactions.ListTransactions;

namespace PayFlowLab.UnitTests.Application.Transactions;

public class TransactionListCursorTests
{
    private static string EncodeJson(string json) => Base64Url.EncodeToString(Encoding.UTF8.GetBytes(json));

    [Fact]
    public void EncodeThenDecode_RoundTripsAllValues()
    {
        // 100 ns precision on the timestamp to prove nothing is lost.
        var cursor = new TransactionListCursor(
            TransactionSortField.CreatedAt,
            SortDirection.Descending,
            TestData.Now.AddTicks(1234567),
            999_999.99m,
            Guid.Parse("0193f4a2-7c5e-7d00-8000-0123456789ab"));

        var token = cursor.Encode();

        Assert.True(TransactionListCursor.TryDecode(token, out var decoded));
        Assert.Equal(cursor, decoded);
        Assert.Equal(DateTimeKind.Utc, decoded!.CreatedAtUtc.Kind);
    }

    [Fact]
    public void Encode_ProducesUrlSafeToken()
    {
        var token = new TransactionListCursor(
            TransactionSortField.Amount, SortDirection.Ascending, TestData.Now, 1m, Guid.NewGuid()).Encode();

        Assert.Matches("^[A-Za-z0-9_-]+$", token);
    }

    [Theory]
    [InlineData("")]
    [InlineData("!!!")]
    [InlineData("bm90IGpzb24")] // "not json"
    public void TryDecode_RejectsNonCursorInput(string token)
    {
        Assert.False(TransactionListCursor.TryDecode(token, out var cursor));
        Assert.Null(cursor);
    }

    [Theory]
    [InlineData("""{"v":2,"s":"CreatedAt","d":"Descending","c":"2026-11-29T10:00:00Z","a":1,"i":"0193f4a2-7c5e-7d00-8000-0123456789ab"}""")]
    [InlineData("""{"v":1,"s":"Status","d":"Descending","c":"2026-11-29T10:00:00Z","a":1,"i":"0193f4a2-7c5e-7d00-8000-0123456789ab"}""")]
    [InlineData("""{"v":1,"s":"CreatedAt","d":"Sideways","c":"2026-11-29T10:00:00Z","a":1,"i":"0193f4a2-7c5e-7d00-8000-0123456789ab"}""")]
    [InlineData("""{"v":1,"s":2,"d":"Descending","c":"2026-11-29T10:00:00Z","a":1,"i":"0193f4a2-7c5e-7d00-8000-0123456789ab"}""")]
    [InlineData("""{"v":1,"s":"CreatedAt","d":"Descending","c":"2026-11-29T10:00:00","a":1,"i":"0193f4a2-7c5e-7d00-8000-0123456789ab"}""")]
    [InlineData("""{"v":1,"s":"CreatedAt","d":"Descending","c":"2026-11-29T10:00:00Z","a":1,"i":"00000000-0000-0000-0000-000000000000"}""")]
    public void TryDecode_RejectsInvalidPayloads(string json)
    {
        Assert.False(TransactionListCursor.TryDecode(EncodeJson(json), out _));
    }

    [Fact]
    public void TryDecode_RejectsOverlongToken()
    {
        Assert.False(TransactionListCursor.TryDecode(new string('A', 513), out _));
    }
}
