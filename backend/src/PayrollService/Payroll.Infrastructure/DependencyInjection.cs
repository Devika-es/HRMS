using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Payroll.Application.Interfaces;
using Payroll.Infrastructure.Persistence;
using Payroll.Infrastructure.Sagas;
using Payroll.Infrastructure.Sagas.Consumers;

namespace Payroll.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddPayrollInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddDbContext<PayrollDbContext>(options =>
            options.UseSqlServer(
                configuration.GetConnectionString("DefaultConnection"),
                b => b.MigrationsAssembly(typeof(PayrollDbContext).Assembly.FullName)));

        services.AddScoped<IPayrollDbContext>(p => p.GetRequiredService<PayrollDbContext>());
        services.AddScoped<ISalaryComputationService, Services.SalaryComputationService>();
        services.AddScoped<IEmployeeIdentityResolver, Services.EmployeeIdentityResolver>();

        var useRabbitMq = !string.IsNullOrEmpty(configuration["RabbitMQ:Host"])
                          && configuration["RabbitMQ:Host"] != "disabled";

        services.AddMassTransit(x =>
        {
            x.SetKebabCaseEndpointNameFormatter();

            x.AddSagaStateMachine<PayrollRunSaga, PayrollSagaState>()
                .EntityFrameworkRepository(r =>
                {
                    r.ConcurrencyMode = ConcurrencyMode.Optimistic;
                    r.ExistingDbContext<PayrollDbContext>();
                    r.UseSqlServer();
                });

            x.AddConsumer<PayrollComputationConsumer>();
            x.AddConsumer<PayrollHRApprovalConsumer>();
            x.AddConsumer<PayrollHRRejectionConsumer>();
            x.AddConsumer<PayrollFinanceApprovalConsumer>();
            x.AddConsumer<PayrollFinanceRejectionConsumer>();
            x.AddConsumer<PayslipGenerationConsumer>();
            x.AddConsumer<DisbursementConsumer>();
            x.AddConsumer<Payroll.Application.Consumers.EmployeeStatusChangedEventConsumer>();
            x.AddConsumer<Payroll.Application.Consumers.AttendanceMarkedEventConsumer>();
            x.AddConsumer<Payroll.Application.Consumers.LeaveApprovedEventConsumer>();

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
                // In-memory transport — works without Docker/RabbitMQ
                x.UsingInMemory((ctx, cfg) => cfg.ConfigureEndpoints(ctx));
            }
        });

        return services;
    }
}
