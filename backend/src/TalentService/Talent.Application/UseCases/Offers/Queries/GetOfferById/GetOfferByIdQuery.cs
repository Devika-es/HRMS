using MediatR;
using Microsoft.EntityFrameworkCore;
using Talent.Application.Interfaces;
using Talent.Domain.Entities;

namespace Talent.Application.UseCases.Offers.Queries.GetOfferById;

public record GetOfferByIdQuery(Guid OfferId) : IRequest<Offer?>;

public class GetOfferByIdQueryHandler : IRequestHandler<GetOfferByIdQuery, Offer?>
{
    private readonly ITalentDbContext _context;
    public GetOfferByIdQueryHandler(ITalentDbContext context) => _context = context;

    public async Task<Offer?> Handle(GetOfferByIdQuery request, CancellationToken cancellationToken)
        => await _context.Offers.AsNoTracking()
            .FirstOrDefaultAsync(o => o.Id == request.OfferId, cancellationToken);
}
