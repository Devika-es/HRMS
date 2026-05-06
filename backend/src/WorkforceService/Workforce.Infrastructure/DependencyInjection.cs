using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Workforce.Application.Interfaces;
using Workforce.Infrastructure.Persistence;
using Workforce.Infrastructure.Services;

namespace Workforce.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddWorkforceInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddDbContext<WorkforceDbContext>(options =>
            options.UseSqlServer(
                configuration.GetConnectionString("WorkforceDbConnection"),
                b => b.MigrationsAssembly(typeof(WorkforceDbContext).Assembly.FullName)));

        services.AddScoped<IWorkforceDbContext>(provider =>
            provider.GetRequiredService<WorkforceDbContext>());

        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUserService, CurrentUserService>();

        var useRabbitMq = !string.IsNullOrEmpty(configuration["RabbitMQ:Host"])
                          && configuration["RabbitMQ:Host"] != "disabled";

        services.AddMassTransit(x =>
        {
            x.SetKebabCaseEndpointNameFormatter();

            // Register consumers from Application layer (e.g. EmployeeCreatedEventConsumer)
            x.AddConsumers(typeof(Workforce.Application.DependencyInjection).Assembly);

            if (useRabbitMq)
            {
                x.UsingRabbitMq((ctx, cfg) =>
                {
                    cfg.Host(configuration["RabbitMQ:Host"] ?? "localhost", "/", h =>
                    {
                        h.Username(configuration["RabbitMQ:Username"] ?? "guest");
                        h.Password(configuration["RabbitMQ:Password"] ?? "guest");
                    });
                    cfg.ConfigureEndpoints(ctx);
                });
            }
            else
            {
                x.UsingInMemory((ctx, cfg) => cfg.ConfigureEndpoints(ctx));
            }
        });

        return services;
    }
}