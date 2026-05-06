using HRMS.Messaging.Events;
using HRMS.Shared.Responses;
using MassTransit;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Workforce.Application.Interfaces;
using Workforce.Domain.Entities;

namespace Workforce.Application.UseCases.Leave.Commands.ApproveLeave;

public class ApproveLeaveCommandHandler : IRequestHandler<ApproveLeaveCommand, Result<bool>>
{
    private readonly IWorkforceDbContext _context;
    private readonly ICurrentUserService _currentUserService;
    private readonly IPublishEndpoint _publishEndpoint;

    public ApproveLeaveCommandHandler(IWorkforceDbContext context, ICurrentUserService currentUserService, IPublishEndpoint publishEndpoint)
    {
        _context = context;
        _currentUserService = currentUserService;
        _publishEndpoint = publishEndpoint;
    }

    public async Task<Result<bool>> Handle(ApproveLeaveCommand request, CancellationToken cancellationToken)
    {
        var leaveRequest = await _context.LeaveRequests
            .FirstOrDefaultAsync(x => x.Id == request.LeaveRequestId, cancellationToken);

        if (leaveRequest == null)
            return Result<bool>.ReturnFailure("Leave request not found.");

        // ── Self-approval check ───────────────────────────────────────────────
        if (_currentUserService.UserId != null && Guid.Parse(_currentUserService.UserId) == leaveRequest.EmployeeId)
            return Result<bool>.ReturnFailure("You cannot approve your own leave request.");

        if (leaveRequest.Status != "Pending")
            return Result<bool>.ReturnFailure($"Leave request is already {leaveRequest.Status}.");

        // ── Role-based approval rules ─────────────────────────────────────────
        // Applicant is Employee → Manager or SystemAdmin can approve
        // Applicant is Manager / PayrollAdmin / RecruitmentManager → only SystemAdmin can approve
        var applicantRole = leaveRequest.ApplicantRole ?? "Employee";
        bool isApplicantEmployee = applicantRole == "Employee";
        bool isApproverSystemAdmin = request.ApproverRoles.Contains("SystemAdmin");
        bool isApproverManager     = request.ApproverRoles.Contains("Manager");

        if (isApplicantEmployee)
        {
            if (!isApproverManager && !isApproverSystemAdmin)
                return Result<bool>.ReturnFailure("Only Manager or SystemAdmin can approve Employee leave requests.");
        }
        else
        {
            // Manager / PayrollAdmin / RecruitmentManager leave — SystemAdmin only
            if (!isApproverSystemAdmin)
                return Result<bool>.ReturnFailure($"Only SystemAdmin can approve leave requests for {applicantRole} role.");
        }

        var totalDays = (leaveRequest.EndDate - leaveRequest.StartDate).Days + 1;

        var balance = await _context.LeaveBalances
            .FirstOrDefaultAsync(x => x.EmployeeId == leaveRequest.EmployeeId && x.LeaveType == leaveRequest.LeaveType, cancellationToken);

        if (balance == null)
        {
            if (!LeavePolicy.DefaultAllocations.TryGetValue(leaveRequest.LeaveType, out var defaultDays))
                return Result<bool>.ReturnFailure($"Unknown leave type '{leaveRequest.LeaveType}'. Cannot approve.");

            balance = new LeaveBalance
            {
                EmployeeId = leaveRequest.EmployeeId,
                LeaveType = leaveRequest.LeaveType,
                TotalDays = defaultDays,
                UsedDays = 0,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = _currentUserService.UserId
            };
            _context.LeaveBalances.Add(balance);
        }

        if (balance.RemainingDays < totalDays)
            return Result<bool>.ReturnFailure("Insufficient leave balance.");

        leaveRequest.Status = "Approved";
        leaveRequest.ApprovedByEmployeeId = _currentUserService.UserId != null ? Guid.Parse(_currentUserService.UserId) : null;

        balance.UsedDays += totalDays;
        balance.UpdatedAt = DateTime.UtcNow;
        balance.UpdatedBy = _currentUserService.UserId;

        await _context.SaveChangesAsync(cancellationToken);

        await _publishEndpoint.Publish(new LeaveApprovedEvent(
            leaveRequest.Id,
            leaveRequest.EmployeeId,
            leaveRequest.StartDate,
            leaveRequest.EndDate,
            leaveRequest.LeaveType,
            leaveRequest.LeaveType == "Unpaid"),
            cancellationToken);

        return Result<bool>.ReturnSuccess(true, "Leave request approved successfully.");
    }
}
