using HRMS.Messaging.Events;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Payroll.Application.Interfaces;
using Payroll.Domain.Entities;
using System;
using System.Threading.Tasks;

namespace Payroll.Infrastructure.Sagas.Consumers;

/// <summary>
/// Caches employee name/code in the Payroll service when a new employee is created.
/// This snapshot is used to denormalize employee identity into payroll records (FR-PAY-14).
/// </summary>
public class EmployeeCreatedEventConsumer : IConsumer<EmployeeCreatedEvent>
{
    private readonly IPayrollDbContext _context;

    public EmployeeCreatedEventConsumer(IPayrollDbContext context)
    {
        _context = context;
    }

    public async Task Consume(ConsumeContext<EmployeeCreatedEvent> context)
    {
        var msg = context.Message;

        var existing = await _context.EmployeeSnapshots
            .FirstOrDefaultAsync(s => s.EmployeeId == msg.EmployeeId, context.CancellationToken);

        if (existing is not null)
        {
            // Update in case name/code changed
            existing.EmployeeCode = msg.EmployeeCode;
            existing.FullName     = $"{msg.FirstName} {msg.LastName}".Trim();
            existing.Email        = msg.Email;
            existing.Department   = msg.Department;
            existing.UpdatedAt    = DateTime.UtcNow;
        }
        else
        {
            _context.EmployeeSnapshots.Add(new PayrollEmployeeSnapshot
            {
                EmployeeId   = msg.EmployeeId,
                EmployeeCode = msg.EmployeeCode,
                FullName     = $"{msg.FirstName} {msg.LastName}".Trim(),
                Email        = msg.Email,
                Department   = msg.Department,
                CreatedAt    = DateTime.UtcNow
            });
        }

        await _context.SaveChangesAsync(context.CancellationToken);
    }
}
