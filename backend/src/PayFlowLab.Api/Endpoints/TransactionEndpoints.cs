using Microsoft.AspNetCore.Mvc;
using Microsoft.OpenApi;
using PayFlowLab.Api.Endpoints.Contracts;
using PayFlowLab.Api.Extensions;
using PayFlowLab.Application.Transactions;
using PayFlowLab.Application.Transactions.CreatePurchase;
using PayFlowLab.Application.Transactions.GetTransactionById;

namespace PayFlowLab.Api.Endpoints;

public static class TransactionEndpoints
{
    public const string IdempotencyKeyHeader = "Idempotency-Key";
    public const string IdempotentReplayedHeader = "Idempotent-Replayed";

    private const string GetTransactionByIdRoute = "GetTransactionById";

    public static IEndpointRouteBuilder MapTransactionEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/transactions").WithTags("Transactions");

        group.MapPost("/purchases", CreatePurchaseAsync)
            .WithName("CreatePurchase")
            .WithSummary("Create a simulated purchase")
            .WithDescription(
                "Creates a SIMULATED purchase and authorizes it against the simulated acquirer. No real payment " +
                "network is contacted and no money moves. Returns 201 for every processed transaction, including " +
                "declined, failed and timed-out ones; read the 'status' field for the business outcome. The " +
                $"'{IdempotencyKeyHeader}' header is required (1-64 visible ASCII characters, unique per merchant) " +
                "so that retries never create duplicate purchases: a replay returns 200 with " +
                $"'{IdempotentReplayedHeader}: true', and reusing a key with a different payload returns 409.")
            // The header is validated in the Application layer (consistent ValidationProblemDetails),
            // so it is bound as nullable; document it as required here.
            .AddOpenApiOperationTransformer((operation, _, _) =>
            {
                var header = operation.Parameters?
                    .OfType<OpenApiParameter>()
                    .FirstOrDefault(p => p.In == ParameterLocation.Header && p.Name == IdempotencyKeyHeader);

                if (header is not null)
                {
                    header.Required = true;
                    header.Description = "Unique per merchant and payment attempt; reuse it only to retry the same request.";
                }

                return Task.CompletedTask;
            })
            .Produces<TransactionDto>(StatusCodes.Status201Created)
            .Produces<TransactionDto>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapGet("/{id:guid}", GetTransactionByIdAsync)
            .WithName(GetTransactionByIdRoute)
            .WithSummary("Get a simulated transaction")
            .WithDescription("Returns a simulated transaction with its acquirer response and processing events.")
            .Produces<TransactionDto>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        return app;
    }

    private static async Task<IResult> CreatePurchaseAsync(
        CreatePurchaseRequest request,
        [FromHeader(Name = IdempotencyKeyHeader)] string? idempotencyKey,
        ICreatePurchaseHandler handler,
        HttpResponse response,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(request.ToCommand(idempotencyKey), cancellationToken);

        if (!result.IsSuccess)
        {
            return result.Error.ToProblemResult();
        }

        var transaction = result.Value.Transaction;

        if (result.Value.WasReplayed)
        {
            response.Headers[IdempotentReplayedHeader] = "true";
            return TypedResults.Ok(transaction);
        }

        return TypedResults.CreatedAtRoute(transaction, GetTransactionByIdRoute, new { id = transaction.Id });
    }

    private static async Task<IResult> GetTransactionByIdAsync(
        Guid id,
        IGetTransactionByIdHandler handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(id, cancellationToken);

        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.Error.ToProblemResult();
    }
}
