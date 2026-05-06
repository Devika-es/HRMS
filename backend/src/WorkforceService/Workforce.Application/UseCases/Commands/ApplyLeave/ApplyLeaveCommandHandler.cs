using HRMS.Shared.Responses;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Threading;
using System.Threading.Tasks;
using Workforce.Application.Interfaces;
using Workforce.Domain.Entities;

namespace Workforce.Application.UseCases.Commands.ApplyLeave;

public class ApplyLeaveCommandHandler : IRequestHandler<ApplyLeaveCommand, Result<Guid>>
{
    private readonly IWorkforceDbContext _context;

    public ApplyLeaveCommandHandler(IWorkforceDbContext context)
    {
        _context = context;
    }

    public async Task<Result<Guid>> Handle(ApplyLeaveCommand request, CancellationToken cancellationToken)
    {
        if (request.EndDate.Date < request.StartDate.Date)
            return Result<Guid>.ReturnFailure("To Date cannot be earlier than From Date.");

        if (string.IsNullOrWhiteSpace(request.Reason) || request.Reason.Trim().Length < 10)
            return Result<Guid>.ReturnFailure("Reason must be at least 10 characters.");

        // Check for overlapping leave requests (Pending or Approved) for same employee
        var overlap = await _context.LeaveRequests
            .AnyAsync(r =>
                r.EmployeeId == request.EmployeeId &&
                r.IsDeleted == false &&
                (r.Status == "Pending" || r.Status == "Approved") &&
                r.StartDate <= request.EndDate &&
                r.EndDate >= request.StartDate,
                cancellationToken);

        if (overlap)
            return Result<Guid>.ReturnFailure("A leave request already exists for the selected dates.");

        var leaveRequest = new LeaveRequest
        {
            EmployeeId    = request.EmployeeId,
            EmployeeEmail = request.EmployeeEmail,
            ApplicantRole = request.ApplicantRole,
            LeaveType     = request.LeaveType,
            StartDate     = request.StartDate,
            EndDate       = request.EndDate,
            Reason        = request.Reason,
            Status        = "Pending"
        };

        _context.LeaveRequests.Add(leaveRequest);
        await _context.SaveChangesAsync(cancellationToken);

        return Result<Guid>.ReturnSuccess(leaveRequest.Id, "Leave request applied successfully.");
    }
}
