using HRMS.Messaging.Events;
using HRMS.Shared.Responses;
using MassTransit;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Threading;
using System.Threading.Tasks;
using Workforce.Application.Common;
using Workforce.Application.Interfaces;

namespace Workforce.Application.UseCases.Attendance.Commands.PunchOut;

public class PunchOutCommandHandler : IRequestHandler<PunchOutCommand, Result<Guid>>
{
    private readonly IWorkforceDbContext _context;
    private readonly ICurrentUserService _currentUserService;
    private readonly IPublishEndpoint _publishEndpoint;

    public PunchOutCommandHandler(IWorkforceDbContext context, ICurrentUserService currentUserService, IPublishEndpoint publishEndpoint)
    {
        _context = context;
        _currentUserService = currentUserService;
        _publishEndpoint = publishEndpoint;
    }

    public async Task<Result<Guid>> Handle(PunchOutCommand request, CancellationToken cancellationToken)
    {
        var userIdString = _currentUserService.UserId;
        if (string.IsNullOrEmpty(userIdString))
            return Result<Guid>.ReturnFailure("User identity not found.");

        var userId = Guid.Parse(userIdString);
        var now = IndianTime.Now;
        var today = now.Date;

        var record = await _context.AttendanceRecords
            .Include(r => r.Shift)
            .FirstOrDefaultAsync(x =>
                x.EmployeeId == userId &&
                x.Date >= today &&
                x.Date < today.AddDays(1),
                cancellationToken);

        if (record == null || record.PunchInTime == null)
            return Result<Guid>.ReturnFailure("You haven't punched in for today.");

        if (record.PunchOutTime != null)
            return Result<Guid>.ReturnFailure("Already punched out for today.");

        record.PunchOutTime = now;
        record.TotalHours = record.PunchOutTime.Value - record.PunchInTime.Value;

        // Determine if late based on shift grace period
        var isLate = false;
        if (record.Shift != null)
        {
            var expectedStart = record.Date + record.Shift.StartTime;
            var grace = expectedStart.AddMinutes(record.Shift.GracePeriodInMinutes);
            isLate = record.PunchInTime.Value > grace;
        }

        record.Status = isLate ? "Late" : "Present";

        await _context.SaveChangesAsync(cancellationToken);

        // Publish complete attendance record — Payroll uses this for salary computation
        await _publishEndpoint.Publish(new AttendanceMarkedEvent(
            userId,
            today,
            record.PunchInTime.Value.TimeOfDay,
            record.PunchOutTime.Value.TimeOfDay,
            isLate),
            cancellationToken);

        return Result<Guid>.ReturnSuccess(record.Id, $"Punched out. Total duration: {record.TotalHours:hh\\:mm\\:ss}");
    }
}
