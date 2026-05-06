using MediatR;
using Talent.Application.Common;
using Talent.Application.Interfaces;
using Talent.Domain.Entities;

namespace Talent.Application.UseCases.Offers.Commands.ApproveOffer;

public record ApproveOfferCommand(Guid OfferId) : IRequest<ActionResponse>;

public class ApproveOfferCommandHandler : IRequestHandler<ApproveOfferCommand, ActionResponse>
{
    private readonly ITalentDbContext _context;

    public ApproveOfferCommandHandler(ITalentDbContext context)
    {
        _context = context;
    }

    public async Task<ActionResponse> Handle(ApproveOfferCommand request, CancellationToken cancellationToken)
    {
        var offer = await _context.Offers.FindAsync([request.OfferId], cancellationToken);
        if (offer is null) return new ActionResponse(false, "Offer not found.");

        var candidate = await _context.Candidates.FindAsync([offer.CandidateId], cancellationToken);
        if (candidate is null) return new ActionResponse(false, "Candidate not found.");

        offer.Status = OfferStatus.Extended;
        candidate.Stage = CandidateStage.OfferExtended;
        candidate.OfferId = offer.Id;
        await _context.SaveChangesAsync(cancellationToken);

        return new ActionResponse(true, $"Offer sent to candidate. CTC: {offer.OfferedCTC:N0}, Joining: {offer.JoiningDate:dd MMM yyyy}.");
    }
}
