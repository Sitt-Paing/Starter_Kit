using Microsoft.Extensions.DependencyInjection;

namespace Starter_Kit.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // Register Application services here as features are added.
        return services;
    }
}
