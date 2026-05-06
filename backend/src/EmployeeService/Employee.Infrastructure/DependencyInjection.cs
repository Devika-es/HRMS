using Employee.Application.Consumers;
using Employee.Infrastructure.Persistence;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Employee.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<EmployeeDbContext>(options =>
            options.UseSqlServer(
                configuration.GetConnectionString("DefaultConnection"),
                b => b.MigrationsAssembly(typeof(EmployeeDbContext).Assembly.FullName)));

        services.AddScoped<Employee.Application.Interfaces.IEmployeeDbContext>(provider => provider.GetRequiredService<EmployeeDbContext>());

        var useRabbitMq = !string.IsNullOrEmpty(configuration["RabbitMQ:Host"])
                          && configuration["RabbitMQ:Host"] != "disabled";

        services.AddMassTransit(x =>
        {
            x.SetKebabCaseEndpointNameFormatter();

            // Register consumers from Application layer
            x.AddConsumers(typeof(Employee.Application.DependencyInjection).Assembly);

            if (useRabbitMq)
            {
                x.UsingRabbitMq((ctx, cfg) =>
                {
                    cfg.Host(configuration["RabbitMQ:Host"] ?? "localhost", "/", h =>
                    {
                        h.Username(configuration["RabbitMQ:Username"] ?? "guest");
                        h.Password(configuration["RabbitMQ:Password"] ?? "guest");
                    });

                    // ── Explicit durable queues with unique names ──────────────────────
                    // Prevents collision with Identity service which also has a
                    // CandidateHiredEventConsumer on the same default queue name.
                    // Durable = true ensures messages survive service restarts.

                    cfg.ReceiveEndpoint("employee-candidate-hired", e =>
                    {
                        e.Durable = true;
                        e.ConfigureConsumer<CandidateHiredEventConsumer>(ctx);
                    });

                    cfg.ReceiveEndpoint("employee-user-registered", e =>
                    {
                        e.Durable = true;
                        e.ConfigureConsumer<UserRegisteredEventConsumer>(ctx);
                    });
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
