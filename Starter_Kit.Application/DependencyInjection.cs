using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Starter_Kit.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // Register Singleton / Transient overrides here before auto-registration if needed.
        // services.AddSingleton<SomeCacheService>();
        // services.AddTransient<SomeTransientService>();

        IEnumerable<Type> serviceTypes = typeof(DependencyInjection).Assembly
            .GetTypes()
            .Where(t => t.IsClass && !t.IsAbstract && t.Name.EndsWith("Service"));

        foreach (Type serviceType in serviceTypes)
        {
            services.TryAddScoped(serviceType);
        }

        return services;
    }
}
