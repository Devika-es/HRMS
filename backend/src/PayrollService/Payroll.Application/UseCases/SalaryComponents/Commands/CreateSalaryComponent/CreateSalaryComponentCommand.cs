using MediatR;
using Payroll.Application.Interfaces;
using Payroll.Domain.Entities;
using System.Threading;
using System.Threading.Tasks;

namespace Payroll.Application.UseCases.SalaryComponents.Commands.CreateSalaryComponent;

public record CreateSalaryComponentCommand(
    string Name,
    string Code,
    string Description,
    ComponentType Type,
    CalculationType CalculationType,
    string? Formula,
    bool IsStatutory
) : IRequest<Guid>;

public class CreateSalaryComponentCommandHandler : IRequestHandler<CreateSalaryComponentCommand, Guid>
{
    private readonly IPayrollDbContext _context;

    public CreateSalaryComponentCommandHandler(IPayrollDbContext context)
    {
        _context = context;
    }

    public async Task<Guid> Handle(CreateSalaryComponentCommand request, CancellationToken cancellationToken)
    {
        var component = new SalaryComponent
        {
            Name = request.Name,
            Code = request.Code,
            Description = request.Description,
            Type = request.Type,
            CalculationType = request.CalculationType,
            Formula = request.Formula,
            IsStatutory = request.IsStatutory
        };

        _context.SalaryComponents.Add(component);
        await _context.SaveChangesAsync(cancellationToken);

        return component.Id;
    }
}
