using MediatR;
using Microsoft.EntityFrameworkCore;
using Payroll.Application.Interfaces;
using Payroll.Domain.Entities;
using System.Threading;
using System.Threading.Tasks;

namespace Payroll.Application.UseCases.SalaryStructures.Queries.GetStructureById;

public record GetStructureByIdQuery(Guid Id) : IRequest<SalaryStructure?>;

public class GetStructureByIdQueryHandler : IRequestHandler<GetStructureByIdQuery, SalaryStructure?>
{
    private readonly IPayrollDbContext _context;

    public GetStructureByIdQueryHandler(IPayrollDbContext context)
    {
        _context = context;
    }

    public async Task<SalaryStructure?> Handle(GetStructureByIdQuery request, CancellationToken cancellationToken)
    {
        return await _context.SalaryStructures
            .FirstOrDefaultAsync(x => x.Id == request.Id && x.IsDeleted == false, cancellationToken);
    }
}
