using MediatR;
using Payroll.Application.Interfaces;
using Payroll.Domain.Entities;
using System.Threading;
using System.Threading.Tasks;

namespace Payroll.Application.UseCases.SalaryAssignments.Commands.AssignSalary;

public record AssignSalaryCommand(
    Guid EmployeeId,
    Guid StructureId,
    decimal CTC,
    DateTime EffectiveFrom,
    string? RevisionReason
) : IRequest<Guid>;

public class AssignSalaryCommandHandler : IRequestHandler<AssignSalaryCommand, Guid>
{
    private readonly IPayrollDbContext _context;

    public AssignSalaryCommandHandler(IPayrollDbContext context)
    {
        _context = context;
    }

    public async Task<Guid> Handle(AssignSalaryCommand request, CancellationToken cancellationToken)
    {
        // Close previous assignment if exists
        var previousAssignment = _context.EmployeeSalaryAssignments
            .Where(a => a.EmployeeId == request.EmployeeId && a.IsDeleted == false && a.EffectiveTo == null)
            .OrderByDescending(a => a.EffectiveFrom)
            .FirstOrDefault();

        if (previousAssignment != null)
        {
            previousAssignment.EffectiveTo = request.EffectiveFrom.AddDays(-1);
        }

        var assignment = new EmployeeSalaryAssignment
        {
            EmployeeId = request.EmployeeId,
            StructureId = request.StructureId,
            CTC = request.CTC,
            EffectiveFrom = request.EffectiveFrom,
            RevisionReason = request.RevisionReason
        };

        _context.EmployeeSalaryAssignments.Add(assignment);
        await _context.SaveChangesAsync(cancellationToken);

        return assignment.Id;
    }
}
