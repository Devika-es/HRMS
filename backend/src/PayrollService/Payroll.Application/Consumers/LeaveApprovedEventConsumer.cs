using HRMS.Messaging.Events;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Payroll.Application.Interfaces;
using Payroll.Domain.Entities;
using System;
using System.Threading.Tasks;

namespace Payroll.Application.Consumers;

/// <summary>
/// Receives leave approval events from Workforce.
///
/// Leave deduction rules:
///   Sick   → NO salary deduction (paid leave)
///   Earned → NO salary deduction (paid leave)
///   Casual → YES salary deduction (LOP)
///   Unpaid → YES salary deduction (LOP)
///
/// Stores a LeaveLopRecord so PayrollComputationConsumer
/// can deduct the correct days during salary calculation.
/// </summary>
public class LeaveApprovedEventConsumer : IConsumer<LeaveApprovedEvent>
{
    private readonly IPayrollDbContext _context;

    public LeaveApprovedEventConsumer(IPayrollDbContext context)
    {
        _context = context;
    }

    public async Task Consume(ConsumeContext<LeaveApprovedEvent> context)
    {
        var e = context.Message;

        // Only Casual and Unpaid leaves result in salary deduction
        bool isLop = e.LeaveType == "Casual" || e.LeaveType == "Unpaid" || e.IsUnpaid;
        if (!isLop) return;

        // Avoid duplicate records if message is redelivered
        var alreadyExists = await _context.LeaveLopRecords
            .AnyAsync(r => r.LeaveRequestId == e.LeaveRequestId);
        if (alreadyExists) return;

        var lopDays = (e.EndDate - e.StartDate).Days + 1;

        // Period is derived from the leave start date (MM-YYYY)
        var period = $"{e.StartDate.Month:D2}-{e.StartDate.Year}";

        _context.LeaveLopRecords.Add(new LeaveLopRecord
        {
            EmployeeId = e.EmployeeId,
            LeaveRequestId = e.LeaveRequestId,
            LeaveType = e.LeaveType,
            LopDays = lopDays,
            Period = period,
            StartDate = e.StartDate,
            EndDate = e.EndDate,
            CreatedAt = DateTime.UtcNow
        });

        await _context.SaveChangesAsync(default);
    }
}
