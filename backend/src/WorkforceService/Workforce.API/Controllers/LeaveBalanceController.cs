using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading.Tasks;
using Workforce.Application.Interfaces;
using Workforce.Application.UseCases.Leave.Commands.SetLeaveBalance;
using Workforce.Domain.Entities;

namespace Workforce.API.Controllers;

[Route("api/v1/[controller]")]
[Route("api/v1/leave/balances")]
[ApiController]
[Authorize]
public class LeaveBalanceController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly IWorkforceDbContext _context;

    public LeaveBalanceController(IMediator mediator, IWorkforceDbContext context)
    {
        _mediator = mediator;
        _context = context;
    }

    /// <summary>Get all leave balances for an employee (Sick, Casual, Earned, Unpaid).</summary>
    [HttpGet("{employeeId:guid}")]
    public async Task<IActionResult> GetBalances(Guid employeeId)
    {
        var existing = await _context.LeaveBalances
            .Where(b => b.EmployeeId == employeeId)
            .ToListAsync();

        var existingTypes = existing.Select(b => b.LeaveType).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var missingDefaults = LeavePolicy.DefaultAllocations
            .Where(policy => !existingTypes.Contains(policy.Key))
            .ToList();

        if (missingDefaults.Count > 0)
        {
            foreach (var (leaveType, totalDays) in missingDefaults)
            {
                _context.LeaveBalances.Add(new LeaveBalance
                {
                    EmployeeId = employeeId,
                    LeaveType = leaveType,
                    TotalDays = totalDays,
                    UsedDays = 0,
                    CreatedAt = DateTime.UtcNow,
                    CreatedBy = "system"
                });
            }

            await _context.SaveChangesAsync(default);
        }

        var balances = await _context.LeaveBalances
            .Where(b => b.EmployeeId == employeeId)
            .OrderBy(b => b.LeaveType)
            .Select(b => new
            {
                b.LeaveType,
                b.TotalDays,
                b.UsedDays,
                b.RemainingDays
            })
            .ToListAsync();

        return Ok(balances);
    }

    /// <summary>
    /// Set or update the leave balance for a specific employee and leave type.
    /// Min Role: HR Manager
    /// </summary>
    [HttpPost("set")]
    [Authorize(Roles = "Manager,SystemAdmin")]
    public async Task<IActionResult> SetBalance([FromBody] SetLeaveBalanceCommand command)
    {
        var result = await _mediator.Send(command);
        if (result.Success) return Ok(result);
        return BadRequest(result);
    }
}
