using MediatR;
using Talent.Application.Interfaces;
using Talent.Domain.Entities;

namespace Talent.Application.UseCases.Offers.Commands.CreateOffer;

public record CreateOfferCommand(
    Guid JobId,
    Guid CandidateId,
    decimal OfferedCTC,
    DateTime JoiningDate,
    int ValidityDays = 7
) : IRequest<OfferCreatedResponse>;

public record OfferCreatedResponse(Guid OfferId, Guid CandidateId, decimal OfferedCTC, DateTime JoiningDate, DateTime ExpiryDate, string Status);

public class CreateOfferCommandHandler : IRequestHandler<CreateOfferCommand, OfferCreatedResponse>
{
    private readonly ITalentDbContext _context;
    public CreateOfferCommandHandler(ITalentDbContext context) => _context = context;

    public async Task<OfferCreatedResponse> Handle(CreateOfferCommand request, CancellationToken cancellationToken)
    {
        var offer = new Offer
        {
            JobId = request.JobId,
            CandidateId = request.CandidateId,
            OfferedCTC = request.OfferedCTC,
            JoiningDate = request.JoiningDate,
            ExpiryDate = DateTime.UtcNow.AddDays(request.ValidityDays),
            Status = OfferStatus.Extended
        };

        _context.Offers.Add(offer);

        var candidate = await _context.Candidates.FindAsync([request.CandidateId], cancellationToken);
        if (candidate is not null)
        {
            candidate.Stage = CandidateStage.OfferExtended;
            candidate.OfferId = offer.Id;
        }

        await _context.SaveChangesAsync(cancellationToken);

        return new OfferCreatedResponse(offer.Id, offer.CandidateId, offer.OfferedCTC, offer.JoiningDate, offer.ExpiryDate, offer.Status.ToString());
    }
}
