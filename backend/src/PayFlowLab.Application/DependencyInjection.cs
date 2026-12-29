using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using PayFlowLab.Application.Merchants;
using PayFlowLab.Application.Merchants.ChangeMerchantStatus;
using PayFlowLab.Application.Merchants.CreateMerchant;
using PayFlowLab.Application.Merchants.GetMerchant;
using PayFlowLab.Application.Merchants.ListMerchants;
using PayFlowLab.Application.Merchants.UpdateMerchant;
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

        services.AddSingleton<MerchantDetailsValidator>();
        services.AddSingleton<ListMerchantsValidator>();
        services.AddScoped<ICreateMerchantHandler, CreateMerchantHandler>();
        services.AddScoped<IGetMerchantHandler, GetMerchantHandler>();
        services.AddScoped<IListMerchantsHandler, ListMerchantsHandler>();
        services.AddScoped<IUpdateMerchantHandler, UpdateMerchantHandler>();
        services.AddScoped<IChangeMerchantStatusHandler, ChangeMerchantStatusHandler>();

        return services;
    }
}
