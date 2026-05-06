using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System;
using System.Linq;
using System.Threading.Tasks;
using Workforce.Domain.Entities;

namespace Workforce.Infrastructure.Persistence;

public static class DbInitializer
{
    public static async Task SeedAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<WorkforceDbContext>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("WorkforceDbInitializer");

        try
        {
            // This will create the database if it doesn't exist and apply all pending migrations
            await context.Database.MigrateAsync();

            if (!context.Shifts.Any())
            {
                context.Shifts.AddRange(
                    new Shift { Name = "General", StartTime = new TimeSpan(9, 0, 0), EndTime = new TimeSpan(18, 0, 0), GracePeriodInMinutes = 15 },
                    new Shift { Name = "Morning", StartTime = new TimeSpan(6, 0, 0), EndTime = new TimeSpan(15, 0, 0), GracePeriodInMinutes = 15 },
                    new Shift { Name = "Evening", StartTime = new TimeSpan(14, 0, 0), EndTime = new TimeSpan(23, 0, 0), GracePeriodInMinutes = 15 },
                    new Shift { Name = "Night", StartTime = new TimeSpan(22, 0, 0), EndTime = new TimeSpan(7, 0, 0), GracePeriodInMinutes = 15 }
                );
                await context.SaveChangesAsync();
                logger.LogInformation("Seeded default shifts.");
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "An error occurred during Workforce database seeding.");
        }
    }
}
