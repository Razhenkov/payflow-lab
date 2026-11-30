using Microsoft.AspNetCore.Mvc;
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
                "declined, failed and timed-out ones; read the 'status' field for the business outcome. An optional " +
                $"'{IdempotencyKeyHeader}' header makes retries safe: a replay returns 200 with " +
                $"'{IdempotentReplayedHeader}: true', and reusing a key with a different payload returns 409.")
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
