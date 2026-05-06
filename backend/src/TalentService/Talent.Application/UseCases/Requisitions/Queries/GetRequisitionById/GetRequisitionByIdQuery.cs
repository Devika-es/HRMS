using MediatR;
using Microsoft.EntityFrameworkCore;
using Talent.Application.Interfaces;
using Talent.Domain.Entities;

namespace Talent.Application.UseCases.Requisitions.Queries.GetRequisitionById;

public record GetRequisitionByIdQuery(Guid Id) : IRequest<JobRequisition?>;

public class GetRequisitionByIdQueryHandler : IRequestHandler<GetRequisitionByIdQuery, JobRequisition?>
{
    private readonly ITalentDbContext _context;
    public GetRequisitionByIdQueryHandler(ITalentDbContext context) => _context = context;

    public async Task<JobRequisition?> Handle(GetRequisitionByIdQuery request, CancellationToken cancellationToken)
        => await _context.JobRequisitions.AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == request.Id, cancellationToken);
}
