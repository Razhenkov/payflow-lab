using PayFlowLab.Application.Common;
using PayFlowLab.Application.Transactions.Abstractions;

namespace PayFlowLab.Application.Transactions.GetTransactionById;

public interface IGetTransactionByIdHandler
{
    Task<Result<TransactionDto>> HandleAsync(Guid id, CancellationToken cancellationToken);
}

public sealed class GetTransactionByIdHandler : IGetTransactionByIdHandler
{
    private readonly ITransactionRepository _repository;

    public GetTransactionByIdHandler(ITransactionRepository repository)
    {
        _repository = repository;
    }

    public async Task<Result<TransactionDto>> HandleAsync(Guid id, CancellationToken cancellationToken)
    {
        var transaction = await _repository.GetByIdAsync(id, cancellationToken);

        return transaction is null
            ? Error.NotFound("transaction_not_found", $"Transaction '{id}' was not found.")
            : TransactionDto.FromDomain(transaction);
    }
}
