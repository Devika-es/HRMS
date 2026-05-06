using HRMS.Shared.Responses;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Workforce.Application.Interfaces;

namespace Workforce.Application.UseCases.Attendance.Queries.GetMyAttendance;

public class GetMyAttendanceQueryHandler
    : IRequestHandler<GetMyAttendanceQuery, Result<List<AttendanceRecordDto>>>
{
    private readonly IWorkforceDbContext _context;
    private readonly ICurrentUserService _currentUserService;

    public GetMyAttendanceQueryHandler(IWorkforceDbContext context, ICurrentUserService currentUserService)
    {
        _context = context;
        _currentUserService = currentUserService;
    }

    public async Task<Result<List<AttendanceRecordDto>>> Handle(
        GetMyAttendanceQuery request,
        CancellationToken cancellationToken)
    {
        var userIdStr = _currentUserService.UserId;
        if (string.IsNullOrEmpty(userIdStr))
            return Result<List<AttendanceRecordDto>>.ReturnFailure("User identity not found.");

        var userId = Guid.Parse(userIdStr);
        var periodStart = new DateTime(request.Year, request.Month, 1);
        var periodEnd = periodStart.AddMonths(1);

        var records = await _context.AttendanceRecords
            .Where(r =>
                r.EmployeeId == userId &&
                !r.IsDeleted &&
                r.Date >= periodStart &&
                r.Date < periodEnd)
            .OrderByDescending(r => r.Date)
            .Select(r => new AttendanceRecordDto
            {
                Id             = r.Id,
                EmployeeId     = r.EmployeeId,
                Date           = r.Date,
                PunchInTime    = r.PunchInTime,
                PunchOutTime   = r.PunchOutTime,
                Status         = r.Status,
                TotalHoursWorked = r.TotalHours.HasValue ? r.TotalHours.Value.TotalHours : (double?)null,
                Remarks        = r.Remarks
            })
            .ToListAsync(cancellationToken);

        return Result<List<AttendanceRecordDto>>.ReturnSuccess(records);
    }
}
