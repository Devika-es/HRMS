using MediatR;
using Payroll.Application.Interfaces;
using Payroll.Domain.Entities;
using System.Threading;
using System.Threading.Tasks;

namespace Payroll.Application.UseCases.SalaryStructures.Commands.CreateSalaryStructure;

public record CreateSalaryStructureCommand(
    string Name,
    string Description,
    Guid GradeId,
    DateTime EffectiveFrom,
    string? ComponentMappings
) : IRequest<Guid>;

public class CreateSalaryStructureCommandHandler : IRequestHandler<CreateSalaryStructureCommand, Guid>
{
    private readonly IPayrollDbContext _context;

    public CreateSalaryStructureCommandHandler(IPayrollDbContext context)
    {
        _context = context;
    }

    public async Task<Guid> Handle(CreateSalaryStructureCommand request, CancellationToken cancellationToken)
    {
        var structure = new SalaryStructure
        {
            Name = request.Name,
            Description = request.Description,
            GradeId = request.GradeId,
            EffectiveFrom = request.EffectiveFrom,
            ComponentMappings = request.ComponentMappings
        };

        _context.SalaryStructures.Add(structure);
        await _context.SaveChangesAsync(cancellationToken);

        return structure.Id;
    }
}
