using HRMS.Shared.Responses;
using MediatR;
using Workforce.Application.Interfaces;
using Microsoft.EntityFrameworkCore;
using System;
using System.Threading;
using System.Threading.Tasks;
using Workforce.Domain.Entities;

namespace Workforce.Application.UseCases.Leave.Commands.SetLeaveBalance;

public record SetLeaveBalanceCommand(Guid EmployeeId, string LeaveType, int TotalDays) : IRequest<Result<Guid>>;

public class SetLeaveBalanceCommandHandler : IRequestHandler<SetLeaveBalanceCommand, Result<Guid>>
{
    private readonly IWorkforceDbContext _context;

    public SetLeaveBalanceCommandHandler(IWorkforceDbContext context)
    {
        _context = context;
    }

    public async Task<Result<Guid>> Handle(SetLeaveBalanceCommand request, CancellationToken cancellationToken)
    {
        var balance = await _context.LeaveBalances
            .FirstOrDefaultAsync(x => x.EmployeeId == request.EmployeeId && x.LeaveType == request.LeaveType, cancellationToken);

        if (balance == null)
        {
            balance = new LeaveBalance
            {
                EmployeeId = request.EmployeeId,
                LeaveType = request.LeaveType,
                TotalDays = request.TotalDays,
                UsedDays = 0,
                CreatedAt = DateTime.UtcNow
            };
            _context.LeaveBalances.Add(balance);
        }
        else
        {
            balance.TotalDays = request.TotalDays;
            balance.UpdatedAt = DateTime.UtcNow;
        }

        await _context.SaveChangesAsync(cancellationToken);

        return Result<Guid>.ReturnSuccess(balance.Id, "Leave balance set successfully.");
    }
}
