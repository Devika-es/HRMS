using Employee.Application.Interfaces;
using HRMS.Shared.Responses;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace Employee.Application.UseCases.Commands.DeleteEmployee;

public record DeleteEmployeeCommand(Guid Id) : IRequest<Result<bool>>;

public class DeleteEmployeeCommandHandler : IRequestHandler<DeleteEmployeeCommand, Result<bool>>
{
    private readonly IEmployeeDbContext _context;

    public DeleteEmployeeCommandHandler(IEmployeeDbContext context)
    {
        _context = context;
    }

    public async Task<Result<bool>> Handle(DeleteEmployeeCommand request, CancellationToken cancellationToken)
    {
        var emp = await _context.Employees
            .FirstOrDefaultAsync(e => e.Id == request.Id, cancellationToken);

        if (emp is null)
            return Result<bool>.ReturnFailure("Employee not found.");

        // Soft delete
        emp.IsDeleted = true;
        emp.Status = "Inactive";

        await _context.SaveChangesAsync(cancellationToken);
        return Result<bool>.ReturnSuccess(true, "Employee deleted successfully.");
    }
}
