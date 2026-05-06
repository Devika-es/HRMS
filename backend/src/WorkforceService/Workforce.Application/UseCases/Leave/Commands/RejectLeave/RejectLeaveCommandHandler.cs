using HRMS.Shared.Responses;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Threading;
using System.Threading.Tasks;
using Workforce.Application.Interfaces;

using Workforce.Application.Common;

namespace Workforce.Application.UseCases.Leave.Commands.RejectLeave;

public class RejectLeaveCommandHandler : IRequestHandler<RejectLeaveCommand, Result<bool>>
{
    private readonly IWorkforceDbContext _context;
    private readonly ICurrentUserService _currentUserService;

    public RejectLeaveCommandHandler(IWorkforceDbContext context, ICurrentUserService currentUserService)
    {
        _context = context;
        _currentUserService = currentUserService;
    }

    public async Task<Result<bool>> Handle(RejectLeaveCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Reason))
            return Result<bool>.ReturnFailure("Rejection reason is required.");

        var leaveRequest = await _context.LeaveRequests
            .FirstOrDefaultAsync(x => x.Id == request.LeaveRequestId, cancellationToken);

        if (leaveRequest == null)
            return Result<bool>.ReturnFailure("Leave request not found.");

        // ── Self-rejection check ──────────────────────────────────────────────
        if (_currentUserService.UserId != null && Guid.Parse(_currentUserService.UserId) == leaveRequest.EmployeeId)
            return Result<bool>.ReturnFailure("You cannot reject your own leave request.");

        if (leaveRequest.Status != "Pending")
            return Result<bool>.ReturnFailure($"Leave request is already {leaveRequest.Status}.");

        // ── Role-based rejection rules ────────────────────────────────────────
        var applicantRole = leaveRequest.ApplicantRole ?? "Employee";
        bool isApplicantEmployee = applicantRole == "Employee";
        bool isApproverSystemAdmin = request.ApproverRoles.Contains("SystemAdmin");
        bool isApproverManager     = request.ApproverRoles.Contains("Manager");

        if (isApplicantEmployee)
        {
            if (!isApproverManager && !isApproverSystemAdmin)
                return Result<bool>.ReturnFailure("Only Manager or SystemAdmin can reject Employee leave requests.");
        }
        else
        {
            if (!isApproverSystemAdmin)
                return Result<bool>.ReturnFailure($"Only SystemAdmin can reject leave requests for {applicantRole} role.");
        }

        leaveRequest.Status = "Rejected";
        leaveRequest.RejectionReason = request.Reason;

        await _context.SaveChangesAsync(cancellationToken);

        return Result<bool>.ReturnSuccess(true, "Leave request rejected.");
    }
}
