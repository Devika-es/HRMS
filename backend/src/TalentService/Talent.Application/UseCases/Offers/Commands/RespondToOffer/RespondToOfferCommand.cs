using HRMS.Messaging.Events;
using MassTransit;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Talent.Application.Common;
using Talent.Application.Interfaces;
using Talent.Domain.Entities;

namespace Talent.Application.UseCases.Offers.Commands.RespondToOffer;

public record RespondToOfferCommand(Guid OfferId, bool Accept) : IRequest<ActionResponse>;

public class RespondToOfferCommandHandler : IRequestHandler<RespondToOfferCommand, ActionResponse>
{
    private readonly ITalentDbContext _context;
    private readonly IPublishEndpoint _publishEndpoint;

    public RespondToOfferCommandHandler(ITalentDbContext context, IPublishEndpoint publishEndpoint)
    {
        _context = context;
        _publishEndpoint = publishEndpoint;
    }

    public async Task<ActionResponse> Handle(RespondToOfferCommand request, CancellationToken cancellationToken)
    {
        var offer = await _context.Offers.FindAsync([request.OfferId], cancellationToken);
        if (offer is null) return new ActionResponse(false, "Offer not found.");

        var candidate = await _context.Candidates
            .Include(c => c.Job)
            .FirstOrDefaultAsync(c => c.Id == offer.CandidateId, cancellationToken);
        if (candidate is null) return new ActionResponse(false, "Candidate not found.");

        if (request.Accept)
        {
            offer.Status    = OfferStatus.Accepted;
            offer.SignedAt  = DateTime.UtcNow;

            // Automatically move to Hired — no manual recruiter step needed
            candidate.Stage = CandidateStage.Hired;

            await _context.SaveChangesAsync(cancellationToken);

            // Split full name into first / last
            var parts     = (candidate.FullName ?? string.Empty).Trim().Split(' ', 2);
            var firstName = parts[0];
            var lastName  = parts.Length > 1 ? parts[1] : "User";

            // Publish event → Employee Service will create the employee record
            await _publishEndpoint.Publish(new CandidateHiredEvent(
                candidate.Id,
                firstName,
                lastName,
                candidate.Email,
                candidate.Job?.Department ?? "General",
                candidate.Job?.Title      ?? "Employee",
                offer.OfferedCTC,
                offer.JoiningDate,
                "Employee"),
                cancellationToken);

            return new ActionResponse(true, "Offer accepted. You have been onboarded as an employee!");
        }

        offer.Status    = OfferStatus.Declined;
        candidate.Stage = CandidateStage.OfferDeclined;
        await _context.SaveChangesAsync(cancellationToken);

        return new ActionResponse(true, "Offer declined.");
    }
}
