using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PayFlowLab.Application.Transactions.Abstractions;
using PayFlowLab.Infrastructure.AcquirerSimulator;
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

        // In-memory until Task 003; singleton so data survives across requests.
        services.AddSingleton<ITransactionRepository, InMemoryTransactionRepository>();
        services.AddSingleton<IAcquirerGateway, BasicAcquirerSimulator>();

        return services;
    }
}
