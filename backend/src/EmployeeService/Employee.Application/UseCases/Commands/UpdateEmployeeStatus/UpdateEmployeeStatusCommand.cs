using Employee.Application.Interfaces;
using Employee.Domain.Entities;
using HRMS.Messaging.Events;
using HRMS.Shared.Responses;
using MassTransit;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace Employee.Application.UseCases.Commands.UpdateEmployeeStatus;

/// <summary>
/// Changes employee status per SRS FR-EMP-07:
/// Active | Probation | NoticePeriod | Suspended | Resigned | Terminated | Alumni
/// </summary>
public record UpdateEmployeeStatusCommand(
    Guid Id,
    string Status,
    DateTime? LastWorkingDate,
    string? TerminationReason) : IRequest<Result<bool>>;

public class UpdateEmployeeStatusCommandHandler : IRequestHandler<UpdateEmployeeStatusCommand, Result<bool>>
{
    private readonly IEmployeeDbContext _context;
    private readonly IPublishEndpoint _publishEndpoint;

    public UpdateEmployeeStatusCommandHandler(IEmployeeDbContext context, IPublishEndpoint publishEndpoint)
    {
        _context = context;
        _publishEndpoint = publishEndpoint;
    }

    public async Task<Result<bool>> Handle(UpdateEmployeeStatusCommand request, CancellationToken cancellationToken)
    {
        if (!System.Array.Exists(EmployeeStatus.All, s => s == request.Status))
            return Result<bool>.ReturnFailure(
                $"Invalid status. Allowed values: {string.Join(", ", EmployeeStatus.All)}");

        var emp = await _context.Employees
            .FirstOrDefaultAsync(e => e.Id == request.Id, cancellationToken);

        if (emp is null)
            return Result<bool>.ReturnFailure("Employee not found.");

        var oldStatus = emp.Status;
        emp.Status = request.Status;

        if (request.Status == EmployeeStatus.Terminated || request.Status == EmployeeStatus.Resigned)
        {
            emp.LastWorkingDate = request.LastWorkingDate;
            emp.TerminationReason = request.TerminationReason;
        }

        if (request.Status == EmployeeStatus.Alumni)
            emp.IsOffboardingComplete = true;

        await _context.SaveChangesAsync(cancellationToken);

        // Notify Payroll (stop salary) and Talent (trigger offboarding) on exit statuses
        await _publishEndpoint.Publish(
            new EmployeeStatusChangedEvent(emp.Id, oldStatus, request.Status, request.LastWorkingDate, request.TerminationReason),
            cancellationToken);

        return Result<bool>.ReturnSuccess(true, $"Employee status updated to '{request.Status}'.");
    }
}
