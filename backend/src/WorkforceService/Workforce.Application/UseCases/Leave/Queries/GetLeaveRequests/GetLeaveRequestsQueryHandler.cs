using HRMS.Shared.Responses;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Workforce.Application.Interfaces;

namespace Workforce.Application.UseCases.Leave.Queries.GetLeaveRequests;

public class GetLeaveRequestsQueryHandler
    : IRequestHandler<GetLeaveRequestsQuery, Result<List<LeaveRequestDto>>>
{
    private readonly IWorkforceDbContext _context;

    public GetLeaveRequestsQueryHandler(IWorkforceDbContext context)
    {
        _context = context;
    }

    public async Task<Result<List<LeaveRequestDto>>> Handle(
        GetLeaveRequestsQuery request,
        CancellationToken cancellationToken)
    {
        try
        {
            var query = _context.LeaveRequests
                .Where(r => !r.IsDeleted)
                .AsQueryable();

            // Non-admin users only see their own requests
            if (!request.IsAdmin && request.EmployeeId.HasValue)
                query = query.Where(r => r.EmployeeId == request.EmployeeId.Value);

            if (!string.IsNullOrWhiteSpace(request.Status))
            {
                var status = request.Status == "PendingManagerApproval" ? "Pending" : request.Status;
                query = query.Where(r => r.Status == status);
            }

            var rawItems = await query
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync(cancellationToken);

            var items = rawItems.Select(r => new LeaveRequestDto
            {
                Id              = r.Id,
                EmployeeId      = r.EmployeeId,
                EmployeeEmail   = r.EmployeeEmail ?? r.CreatedBy,
                EmployeeName    = r.EmployeeEmail ?? r.CreatedBy,
                LeaveType       = r.LeaveType,
                StartDate       = r.StartDate,
                EndDate         = r.EndDate,
                WorkingDays     = CountWorkingDays(r.StartDate, r.EndDate),
                Reason          = r.Reason,
                Status          = r.Status,
                ApprovedByName  = r.UpdatedBy,
                RejectionReason = r.RejectionReason,
                CreatedAt       = r.CreatedAt,
                CreatedBy       = r.CreatedBy
            }).ToList();

            return Result<List<LeaveRequestDto>>.ReturnSuccess(items);
        }
        catch (Exception ex)
        {
            return Result<List<LeaveRequestDto>>.ReturnFailure($"Error loading leaves: {ex.Message} | Stack: {ex.StackTrace}");
        }
    }

    private static int CountWorkingDays(DateTime start, DateTime end)
    {
        if (end.Date < start.Date) return 0;

        var days = 0;
        for (var date = start.Date; date <= end.Date; date = date.AddDays(1))
        {
            if (date.DayOfWeek is not DayOfWeek.Saturday and not DayOfWeek.Sunday)
                days++;
        }

        return days;
    }
}
