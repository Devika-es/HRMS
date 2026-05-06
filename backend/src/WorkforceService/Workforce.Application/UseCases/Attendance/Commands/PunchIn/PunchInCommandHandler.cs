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
using Workforce.Domain.Entities;

namespace Workforce.Application.UseCases.Attendance.Commands.PunchIn;

public class PunchInCommandHandler : IRequestHandler<PunchInCommand, Result<Guid>>
{
    private readonly IWorkforceDbContext _context;
    private readonly ICurrentUserService _currentUserService;
    private readonly IPublishEndpoint _publishEndpoint;

    public PunchInCommandHandler(IWorkforceDbContext context, ICurrentUserService currentUserService, IPublishEndpoint publishEndpoint)
    {
        _context = context;
        _currentUserService = currentUserService;
        _publishEndpoint = publishEndpoint;
    }

    public async Task<Result<Guid>> Handle(PunchInCommand request, CancellationToken cancellationToken)
    {
        var userIdString = _currentUserService.UserId;
        if (string.IsNullOrEmpty(userIdString))
            return Result<Guid>.ReturnFailure("User identity not found.");

        var userId = Guid.Parse(userIdString);
        var now = IndianTime.Now;
        var today = now.Date;

        var existingRecord = await _context.AttendanceRecords
            .FirstOrDefaultAsync(x =>
                x.EmployeeId == userId &&
                x.Date >= today &&
                x.Date < today.AddDays(1),
                cancellationToken);

        if (existingRecord != null && existingRecord.PunchInTime != null)
            return Result<Guid>.ReturnFailure("Already punched in for today.");

        var record = existingRecord ?? new AttendanceRecord
        {
            EmployeeId = userId,
            Date = today,
            Status = "InProgress"
        };

        record.PunchInTime = now;
        record.Status = "InProgress";

        if (existingRecord == null)
            _context.AttendanceRecords.Add(record);

        await _context.SaveChangesAsync(cancellationToken);

        await _publishEndpoint.Publish(new AttendanceMarkedEvent(
            userId, today, record.PunchInTime!.Value.TimeOfDay, null, false),
            cancellationToken);

        return Result<Guid>.ReturnSuccess(record.Id, "Punched in successfully.");
    }
}
