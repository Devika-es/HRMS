using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Talent.Application.Interfaces;
using Talent.Infrastructure.Persistence;

namespace Talent.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddTalentInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<TalentDbContext>(options =>
            options.UseSqlServer(
                configuration.GetConnectionString("DefaultConnection"),
                b => b.MigrationsAssembly(typeof(TalentDbContext).Assembly.FullName)));

        services.AddScoped<ITalentDbContext>(provider => provider.GetRequiredService<TalentDbContext>());

        var useRabbitMq = !string.IsNullOrEmpty(configuration["RabbitMQ:Host"])
                          && configuration["RabbitMQ:Host"] != "disabled";

        services.AddMassTransit(x =>
        {
            x.SetKebabCaseEndpointNameFormatter();

            // Register consumers from Application layer
            x.AddConsumers(typeof(Talent.Application.DependencyInjection).Assembly);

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
