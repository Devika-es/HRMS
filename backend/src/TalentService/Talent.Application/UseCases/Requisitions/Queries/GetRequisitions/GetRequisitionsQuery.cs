using MediatR;
using Microsoft.EntityFrameworkCore;
using Talent.Application.Interfaces;
using Talent.Domain.Entities;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Talent.Application.UseCases.Requisitions.Queries.GetRequisitions;

public record GetRequisitionsQuery() : IRequest<List<JobRequisition>>;

public class GetRequisitionsQueryHandler : IRequestHandler<GetRequisitionsQuery, List<JobRequisition>>
{
    private readonly ITalentDbContext _context;

    public GetRequisitionsQueryHandler(ITalentDbContext context)
    {
        _context = context;
    }

    public async Task<List<JobRequisition>> Handle(GetRequisitionsQuery request, CancellationToken cancellationToken)
    {
        return await _context.JobRequisitions
            .Where(x => x.IsDeleted == false)
            .ToListAsync(cancellationToken);
    }
}
