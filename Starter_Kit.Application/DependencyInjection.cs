using Microsoft.Extensions.DependencyInjection;

namespace Starter_Kit.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        IEnumerable<Type> serviceTypes = typeof(DependencyInjection).Assembly
            .GetTypes()
            .Where(t => t.IsClass && !t.IsAbstract && t.Name.EndsWith("Service"));

        foreach (Type serviceType in serviceTypes)
        {
            services.AddScoped(serviceType);
        }

        return services;
    }
}
