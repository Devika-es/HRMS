using Microsoft.Extensions.DependencyInjection;
using System.Reflection;

namespace Talent.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddTalentApplication(this IServiceCollection services)
    {
        services.AddMediatR(cfg => {
            cfg.RegisterServicesFromAssembly(Assembly.GetExecutingAssembly());
        });

        return services;
    }
}
