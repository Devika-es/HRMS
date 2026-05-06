using MediatR;
using Microsoft.EntityFrameworkCore;
using Payroll.Application.Interfaces;
using Payroll.Domain.Entities;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Payroll.Application.UseCases.SalaryComponents.Queries.GetComponents;

public record GetComponentsQuery() : IRequest<List<SalaryComponent>>;

public class GetComponentsQueryHandler : IRequestHandler<GetComponentsQuery, List<SalaryComponent>>
{
    private readonly IPayrollDbContext _context;

    public GetComponentsQueryHandler(IPayrollDbContext context)
    {
        _context = context;
    }

    public async Task<List<SalaryComponent>> Handle(GetComponentsQuery request, CancellationToken cancellationToken)
    {
        return await _context.SalaryComponents
            .Where(x => x.IsDeleted == false)
            .ToListAsync(cancellationToken);
    }
}
