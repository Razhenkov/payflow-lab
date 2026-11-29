using Microsoft.Extensions.DependencyInjection;

namespace PayFlowLab.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        return services;
    }
}
