using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PayFlowLab.Infrastructure.Persistence;

namespace PayFlowLab.Infrastructure;

public static class DependencyInjection
{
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

        return services;
    }
}
