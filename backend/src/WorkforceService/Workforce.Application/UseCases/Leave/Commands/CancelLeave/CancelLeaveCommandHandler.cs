using HRMS.Shared.Responses;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System.Threading;
using System.Threading.Tasks;
using Workforce.Application.Interfaces;

namespace Workforce.Application.UseCases.Leave.Commands.CancelLeave;

public class CancelLeaveCommandHandler : IRequestHandler<CancelLeaveCommand, Result<bool>>
{
    private readonly IWorkforceDbContext _context;

    public CancelLeaveCommandHandler(IWorkforceDbContext context)
    {
        _context = context;
    }

    public async Task<Result<bool>> Handle(CancelLeaveCommand request, CancellationToken cancellationToken)
    {
        var leaveRequest = await _context.LeaveRequests
            .FirstOrDefaultAsync(x => x.Id == request.LeaveRequestId, cancellationToken);

        if (leaveRequest == null)
            return Result<bool>.ReturnFailure("Leave request not found.");

        if (leaveRequest.Status != "Pending")
            return Result<bool>.ReturnFailure($"Leave request is already {leaveRequest.Status}.");

        leaveRequest.Status = "Cancelled";
        await _context.SaveChangesAsync(cancellationToken);

        return Result<bool>.ReturnSuccess(true, "Leave request cancelled.");
    }
}
