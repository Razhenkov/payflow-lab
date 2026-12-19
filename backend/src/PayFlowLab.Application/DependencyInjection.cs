using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using PayFlowLab.Application.Transactions.CreatePurchase;
using PayFlowLab.Application.Transactions.GetTransactionById;
using PayFlowLab.Application.Transactions.ListTransactions;

namespace PayFlowLab.Application;

public static class DependencyInjection
{
    /// <summary>
    /// Registers application use cases. The host must also register
    /// <see cref="Transactions.TransactionProcessingOptions"/> (bound from configuration).
    /// </summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);

        services.AddScoped<CreatePurchaseValidator>();
        services.AddScoped<ICreatePurchaseHandler, CreatePurchaseHandler>();
        services.AddScoped<IGetTransactionByIdHandler, GetTransactionByIdHandler>();
        services.AddSingleton<ListTransactionsValidator>();
        services.AddScoped<IListTransactionsHandler, ListTransactionsHandler>();

        return services;
    }
}
