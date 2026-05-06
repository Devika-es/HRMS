using HRMS.Messaging.Events;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using System;
using System.Threading.Tasks;
using Workforce.Application.Interfaces;
using Workforce.Domain.Entities;

namespace Workforce.Application.Consumers;

/// <summary>
/// When a new employee is created in EmployeeService, this consumer
/// automatically initializes their leave balances for the current year.
/// </summary>
public class EmployeeCreatedEventConsumer : IConsumer<EmployeeCreatedEvent>
{
    private readonly IWorkforceDbContext _context;

    public EmployeeCreatedEventConsumer(IWorkforceDbContext context)
    {
        _context = context;
    }

    public async Task Consume(ConsumeContext<EmployeeCreatedEvent> context)
    {
        var employeeId = context.Message.EmployeeId;

        // Avoid duplicate seeding if already exists
        var alreadyExists = await _context.LeaveBalances
            .AnyAsync(b => b.EmployeeId == employeeId);

        if (alreadyExists) return;

        foreach (var (leaveType, totalDays) in LeavePolicy.DefaultAllocations)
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
}
