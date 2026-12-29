using PayFlowLab.Application.Common;

namespace PayFlowLab.Application.Merchants;

internal static class MerchantErrors
{
    public static Error NotFound(Guid merchantId) =>
        Error.NotFound("merchant_not_found", $"Merchant '{merchantId}' was not found.");

    public static Error ConcurrentChange(Guid merchantId) =>
        Error.Conflict("merchant_changed_concurrently",
            $"Merchant '{merchantId}' was changed by another request. Read it again and retry.");
}
