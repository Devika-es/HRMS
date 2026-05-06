using HRMS.Messaging.Events;
using HRMS.Shared.Constants;
using Identity.Domain.Entities;
using MassTransit;
using Microsoft.AspNetCore.Identity;
using System.Threading.Tasks;

namespace Identity.Application.Consumers;

/// <summary>
/// When Talent approves an offer and marks a candidate as Hired,
/// Identity can auto-provision a user account for the new employee.
/// </summary>
public class CandidateHiredEventConsumer : IConsumer<CandidateHiredEvent>
{
    private readonly UserManager<User> _userManager;
    private readonly RoleManager<Role> _roleManager;

    public CandidateHiredEventConsumer(UserManager<User> userManager, RoleManager<Role> roleManager)
    {
        _userManager = userManager;
        _roleManager = roleManager;
    }

    public async Task Consume(ConsumeContext<CandidateHiredEvent> context)
    {
        var user = await _userManager.FindByEmailAsync(context.Message.Email);
        if (user is null) return;

        var targetRole = string.IsNullOrWhiteSpace(context.Message.TargetRole)
            ? Roles.Employee
            : context.Message.TargetRole;

        if (!await _roleManager.RoleExistsAsync(targetRole))
            targetRole = Roles.Employee;

        var currentRoles = await _userManager.GetRolesAsync(user);
        if (currentRoles.Count > 0)
            await _userManager.RemoveFromRolesAsync(user, currentRoles);

        await _userManager.AddToRoleAsync(user, targetRole);
    }
}
