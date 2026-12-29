using System.Globalization;
using PayFlowLab.Application.Common;
using PayFlowLab.Application.Transactions.CreatePurchase;
using PayFlowLab.Domain.Common;
using PayFlowLab.Domain.Transactions;

namespace PayFlowLab.Application.Transactions.ListTransactions;

/// <summary>
/// Parses and validates <see cref="ListTransactionsQuery"/>. Field keys are the query parameter names.
/// Empty values are treated as not given. Enum, currency and sort values are case-insensitive.
/// </summary>
public sealed class ListTransactionsValidator
{
    // ISO 8601 with a mandatory 'Z' or offset; fractional seconds optional. Kind tells whether a zone was given.
    private const string DateTimeFormat = "yyyy-MM-dd'T'HH:mm:ss.FFFFFFFK";

    public Result<TransactionListCriteria> Validate(ListTransactionsQuery query)
    {
        ArgumentNullException.ThrowIfNull(query);

        var errors = new Dictionary<string, List<string>>();

        void Add(string field, string message)
        {
            if (!errors.TryGetValue(field, out var list))
            {
                errors[field] = list = [];
            }

            list.Add(message);
        }

        var pageSize = ParseInt(query.PageSize, "pageSize", TransactionListCriteria.DefaultPageSize,
            1, TransactionListCriteria.MaxPageSize, Add);

        var merchantId = ParseIdentifier(query.MerchantId, "merchantId", Add);
        var terminalId = ParseIdentifier(query.TerminalId, "terminalId", Add);

        var statuses = new List<TransactionStatus>();
        foreach (var value in query.Status ?? [])
        {
            if (IsBlank(value))
            {
                continue;
            }

            if (TryParseEnumName<TransactionStatus>(value, out var status))
            {
                if (!statuses.Contains(status))
                {
                    statuses.Add(status);
                }
            }
            else
            {
                Add("status", AllowedValuesMessage<TransactionStatus>("status"));
            }
        }

        var type = ParseEnum<TransactionType>(query.Type, "type", Add);
        var processingOutcome = ParseEnum<ProcessingOutcome>(query.ProcessingOutcome, "processingOutcome", Add);

        Currency? currency = null;
        if (!IsBlank(query.Currency))
        {
            if (Currency.IsSupported(query.Currency))
            {
                currency = Currency.Create(query.Currency!);
            }
            else
            {
                Add("currency", $"currency must be one of: {string.Join(", ", Currency.Supported)}.");
            }
        }

        string? merchantReference = null;
        if (!IsBlank(query.MerchantReference))
        {
            if (query.MerchantReference!.Length > CreatePurchaseValidator.MaxMerchantReferenceLength)
            {
                Add("merchantReference",
                    $"merchantReference must not exceed {CreatePurchaseValidator.MaxMerchantReferenceLength} characters.");
            }
            else
            {
                merchantReference = query.MerchantReference;
            }
        }

        var createdFrom = ParseDateTime(query.CreatedFrom, "createdFrom", Add);
        var createdTo = ParseDateTime(query.CreatedTo, "createdTo", Add);
        if (createdFrom is not null && createdTo is not null && createdTo <= createdFrom)
        {
            Add("createdTo", "createdTo must be later than createdFrom.");
        }

        var minAmount = ParseAmount(query.MinAmount, "minAmount", Add);
        var maxAmount = ParseAmount(query.MaxAmount, "maxAmount", Add);
        if (minAmount is not null && maxAmount is not null && maxAmount < minAmount)
        {
            Add("maxAmount", "maxAmount must be greater than or equal to minAmount.");
        }

        var sortBy = TransactionSortField.CreatedAt;
        if (!IsBlank(query.SortBy))
        {
            switch (query.SortBy!.Trim().ToLowerInvariant())
            {
                case "createdat":
                    sortBy = TransactionSortField.CreatedAt;
                    break;
                case "amount":
                    sortBy = TransactionSortField.Amount;
                    break;
                default:
                    Add("sortBy", "sortBy must be one of: createdAt, amount.");
                    break;
            }
        }

        var sortDirection = SortDirection.Descending;
        if (!IsBlank(query.SortDirection))
        {
            switch (query.SortDirection!.Trim().ToLowerInvariant())
            {
                case "asc":
                    sortDirection = SortDirection.Ascending;
                    break;
                case "desc":
                    sortDirection = SortDirection.Descending;
                    break;
                default:
                    Add("sortDirection", "sortDirection must be one of: asc, desc.");
                    break;
            }
        }

        // A cursor is only meaningful for the sort it was issued for. Filters are not encoded: changing them
        // between pages simply continues the new list from the same position.
        TransactionListCursor? after = null;
        if (!IsBlank(query.Cursor))
        {
            if (!TransactionListCursor.TryDecode(query.Cursor!.Trim(), out after))
            {
                Add("cursor", "cursor is not valid. Use the nextCursor value from a previous response.");
            }
            else if (after!.SortBy != sortBy || after.SortDirection != sortDirection)
            {
                Add("cursor", "cursor was issued for a different sortBy or sortDirection; use the same values on every page.");
                after = null;
            }
        }

        if (errors.Count > 0)
        {
            return Error.Validation(errors.ToDictionary(e => e.Key, e => e.Value.ToArray()));
        }

        return new TransactionListCriteria
        {
            PageSize = pageSize,
            After = after,
            MerchantId = merchantId,
            TerminalId = terminalId,
            Statuses = statuses,
            Type = type,
            ProcessingOutcome = processingOutcome,
            Currency = currency,
            MerchantReference = merchantReference,
            CreatedFromUtc = createdFrom,
            CreatedToUtc = createdTo,
            MinAmount = minAmount,
            MaxAmount = maxAmount,
            SortBy = sortBy,
            SortDirection = sortDirection
        };
    }

    private static bool IsBlank(string? value) => string.IsNullOrWhiteSpace(value);

    private static int ParseInt(
        string? value, string field, int defaultValue, int min, int max, Action<string, string> add)
    {
        if (IsBlank(value))
        {
            return defaultValue;
        }

        if (int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var number)
            && number >= min && number <= max)
        {
            return number;
        }

        add(field, $"{field} must be a whole number from {min} to {max}.");
        return defaultValue;
    }

    private static string? ParseIdentifier(string? value, string field, Action<string, string> add)
    {
        if (IsBlank(value))
        {
            return null;
        }

        if (IdentifierRules.IsValid(value))
        {
            return value;
        }

        add(field, IdentifierRules.FormatMessage(field));
        return null;
    }

    private static TEnum? ParseEnum<TEnum>(string? value, string field, Action<string, string> add)
        where TEnum : struct, Enum
    {
        if (IsBlank(value))
        {
            return null;
        }

        if (TryParseEnumName<TEnum>(value!, out var parsed))
        {
            return parsed;
        }

        add(field, AllowedValuesMessage<TEnum>(field));
        return null;
    }

    // Accepts names only (case-insensitive): Enum.TryParse would also accept numbers such as "2" or "99".
    private static bool TryParseEnumName<TEnum>(string value, out TEnum result)
        where TEnum : struct, Enum
    {
        var name = Enum.GetNames<TEnum>()
            .FirstOrDefault(n => string.Equals(n, value.Trim(), StringComparison.OrdinalIgnoreCase));

        if (name is null)
        {
            result = default;
            return false;
        }

        result = Enum.Parse<TEnum>(name);
        return true;
    }

    private static string AllowedValuesMessage<TEnum>(string field)
        where TEnum : struct, Enum =>
        $"{field} must be one of: {string.Join(", ", Enum.GetNames<TEnum>())}.";

    private static DateTime? ParseDateTime(string? value, string field, Action<string, string> add)
    {
        if (IsBlank(value))
        {
            return null;
        }

        if (DateTime.TryParseExact(value!.Trim(), DateTimeFormat, CultureInfo.InvariantCulture,
                DateTimeStyles.RoundtripKind, out var parsed)
            && parsed.Kind != DateTimeKind.Unspecified)
        {
            return parsed.ToUniversalTime();
        }

        add(field,
            $"{field} must be an ISO 8601 date-time with 'Z' or an offset, e.g. 2026-12-18T10:00:00Z " +
            "(URL-encode '+' as %2B).");
        return null;
    }

    private static decimal? ParseAmount(string? value, string field, Action<string, string> add)
    {
        if (IsBlank(value))
        {
            return null;
        }

        if (decimal.TryParse(value, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var amount)
            && amount > 0
            && Money.HasValidPrecision(amount))
        {
            return amount;
        }

        add(field, $"{field} must be a number greater than zero with at most {Money.MaxDecimalPlaces} decimal places.");
        return null;
    }
}
