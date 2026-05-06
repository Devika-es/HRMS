using Identity.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using HRMS.Shared.Constants;

namespace Identity.Infrastructure.Persistence;

public static class DbInitializer
{
    private record SeedUser(string FirstName, string LastName, string Email, string Password, string Role);

    private static readonly List<SeedUser> SeedUsers =
    [
        new("System",  "Administrator", "admin@peoplecore.in",          "Admin@PeopleCore#2024",  Roles.SystemAdmin),
        new("Priya",   "Mehta",         "priya.mehta@peoplecore.in",    "Priya@M3hta#2024",      Roles.Manager),
        new("Vikram",  "Nair",          "vikram.nair@peoplecore.in",    "V1kram@Na1r#2024",      Roles.PayrollAdmin),
        new("Raj",     "Admin",         "raj.admin@peoplecore.com",     "R@jAdmin#2026$Core",    Roles.RecruitmentManager),
        new("Rahul",   "Sharma",        "rahul.sharma@peoplecore.in",   "R@hul$Sh@rma#2024",     Roles.Employee),
        new("Devika",  "ES",            "devikaes@gmail.com",           "Dev1ka@2024#ES",        Roles.Candidate),
    ];

    public static async Task SeedAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<User>>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("DbInitializer");

        // ── Ensure DB exists and all migrations are applied ───────────────────
        var dbContext = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
        await dbContext.Database.MigrateAsync();

        try
        {
            foreach (var seed in SeedUsers)
            {
                var existing = await userManager.FindByEmailAsync(seed.Email);
                if (existing != null) continue;

                var user = new User
                {
                    UserName = seed.Email,
                    Email = seed.Email,
                    FirstName = seed.FirstName,
                    LastName = seed.LastName,
                    EmailConfirmed = true,
                    LockoutEnabled = true,
                    CreatedAt = DateTime.UtcNow,
                    CreatedBy = "System"
                };

                var result = await userManager.CreateAsync(user, seed.Password);
                if (result.Succeeded)
                {
                    await userManager.AddToRoleAsync(user, seed.Role);
                    logger.LogInformation("Seeded user {Email} with role {Role}", seed.Email, seed.Role);
                }
                else
                {
                    logger.LogError("Failed to seed {Email}: {Errors}", seed.Email,
                        string.Join(", ", result.Errors.Select(e => e.Description)));
                }
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "An error occurred during database seeding.");
        }
    }
}
