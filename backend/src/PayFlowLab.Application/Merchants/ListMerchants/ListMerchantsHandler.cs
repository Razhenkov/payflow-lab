using System.Globalization;
using PayFlowLab.Application.Common;
using PayFlowLab.Application.Merchants.Abstractions;
using PayFlowLab.Domain.Merchants;

namespace PayFlowLab.Application.Merchants.ListMerchants;

public interface IListMerchantsHandler
{
    Task<Result<CursorPage<MerchantDto>>> HandleAsync(ListMerchantsQuery query, CancellationToken cancellationToken);
}

public sealed class ListMerchantsHandler : IListMerchantsHandler
{
    private readonly ListMerchantsValidator _validator;
    private readonly IMerchantRepository _repository;

    public ListMerchantsHandler(ListMerchantsValidator validator, IMerchantRepository repository)
    {
        _validator = validator;
        _repository = repository;
    }

    public async Task<Result<CursorPage<MerchantDto>>> HandleAsync(
        ListMerchantsQuery query,
        CancellationToken cancellationToken)
    {
        var validation = _validator.Validate(query);
        if (!validation.IsSuccess)
        {
            return validation.Error;
        }

        var criteria = validation.Value;

        // One extra row tells whether a next page exists.
        var rows = await _repository.ListAsync(criteria, criteria.PageSize + 1, cancellationToken);

        if (rows.Count <= criteria.PageSize)
        {
            return new CursorPage<MerchantDto>(rows, criteria.PageSize, NextCursor: null);
        }

        var items = rows.Take(criteria.PageSize).ToArray();
        return new CursorPage<MerchantDto>(items, criteria.PageSize, MerchantListCursor.After(items[^1]).Encode());
    }
}

/// <summary>
/// Parses and validates <see cref="ListMerchantsQuery"/>. Field keys are the query parameter names.
/// </summary>
public sealed class ListMerchantsValidator
{
    public Result<MerchantListCriteria> Validate(ListMerchantsQuery query)
    {
        ArgumentNullException.ThrowIfNull(query);

        var errors = new Dictionary<string, string[]>();

        var pageSize = MerchantListCriteria.DefaultPageSize;
        if (!string.IsNullOrWhiteSpace(query.PageSize)
            && !(int.TryParse(query.PageSize, NumberStyles.None, CultureInfo.InvariantCulture, out pageSize)
                 && pageSize is >= 1 and <= MerchantListCriteria.MaxPageSize))
        {
            errors["pageSize"] = [$"pageSize must be a whole number from 1 to {MerchantListCriteria.MaxPageSize}."];
        }

        MerchantStatus? status = null;
        if (!string.IsNullOrWhiteSpace(query.Status))
        {
            // Names only (case-insensitive); Enum.TryParse would also accept numbers.
            var name = Enum.GetNames<MerchantStatus>()
                .FirstOrDefault(n => string.Equals(n, query.Status.Trim(), StringComparison.OrdinalIgnoreCase));
            if (name is null)
            {
                errors["status"] = [$"status must be one of: {string.Join(", ", Enum.GetNames<MerchantStatus>())}."];
            }
            else
            {
                status = Enum.Parse<MerchantStatus>(name);
            }
        }

        string? nameContains = null;
        Guid? merchantId = null;
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim();
            if (search.Length > MerchantListCriteria.MaxSearchLength)
            {
                errors["search"] = [$"search must be at most {MerchantListCriteria.MaxSearchLength} characters."];
            }
            else if (Guid.TryParse(search, out var id))
            {
                merchantId = id;
            }
            else
            {
                nameContains = search;
            }
        }

        MerchantListCursor? after = null;
        if (!string.IsNullOrWhiteSpace(query.Cursor) && !MerchantListCursor.TryDecode(query.Cursor.Trim(), out after))
        {
            errors["cursor"] = ["cursor is not valid. Use the nextCursor value from a previous response."];
        }

        if (errors.Count > 0)
        {
            return Error.Validation(errors);
        }

        return new MerchantListCriteria
        {
            PageSize = pageSize,
            After = after,
            Status = status,
            NameContains = nameContains,
            MerchantId = merchantId
        };
    }
}
