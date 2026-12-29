using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PayFlowLab.Application.Merchants.Abstractions;
using PayFlowLab.Application.Merchants.Contracts;
using PayFlowLab.Application.Transactions.Abstractions;
using PayFlowLab.Infrastructure.AcquirerSimulator;
using PayFlowLab.Infrastructure.Merchants;
using PayFlowLab.Infrastructure.Persistence;
using PayFlowLab.Infrastructure.Transactions;

namespace PayFlowLab.Infrastructure;

public static class DependencyInjection
{
    /// <summary>
    /// Registers infrastructure services. The host must also register
    /// <see cref="AcquirerSimulatorOptions"/> (bound from configuration).
    /// </summary>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Connection string 'DefaultConnection' is not configured. " +
                "Set it via appsettings or the ConnectionStrings__DefaultConnection environment variable.");
        }

        services.AddDbContext<PayFlowLabDbContext>(options =>
            options.UseNpgsql(connectionString));

        services.AddScoped<ITransactionRepository, EfTransactionRepository>();
        services.AddSingleton<IAcquirerGateway, BasicAcquirerSimulator>();

        services.AddScoped<IMerchantRepository, EfMerchantRepository>();
        services.AddScoped<IMerchantDirectory, MerchantDirectory>();

        return services;
    }
}
