using MediatR;
using Microsoft.EntityFrameworkCore;
using Talent.Application.Interfaces;
using Talent.Domain.Entities;

namespace Talent.Application.UseCases.Offers.Commands.HandleDocuSignWebhook;

/// <summary>
/// FR-REC-06: DocuSign webhook callback — updates offer status when candidate signs (UC-08 Step 15).
/// Accepted → triggers onboarding (FR-REC-07).
/// </summary>
public record HandleDocuSignWebhookCommand(
    string EnvelopeId,
    string Status // "completed" = signed, "declined" = declined
) : IRequest<bool>;

public class HandleDocuSignWebhookCommandHandler : IRequestHandler<HandleDocuSignWebhookCommand, bool>
{
    private readonly ITalentDbContext _context;
    public HandleDocuSignWebhookCommandHandler(ITalentDbContext context) => _context = context;

    public async Task<bool> Handle(HandleDocuSignWebhookCommand request, CancellationToken cancellationToken)
    {
        var offer = await _context.Offers
            .FirstOrDefaultAsync(o => o.DocuSignEnvelopeId == request.EnvelopeId, cancellationToken);
        if (offer is null) return false;

        if (request.Status == "completed")
        {
            offer.Status = OfferStatus.Accepted;
            offer.SignedAt = DateTime.UtcNow;

            var candidate = await _context.Candidates.FindAsync([offer.CandidateId], cancellationToken);
            if (candidate is not null)
                candidate.Stage = CandidateStage.Hired;
        }
        else if (request.Status == "declined")
        {
            offer.Status = OfferStatus.Declined;

            var candidate = await _context.Candidates.FindAsync([offer.CandidateId], cancellationToken);
            if (candidate is not null)
                candidate.Stage = CandidateStage.OfferDeclined;
        }

        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }
}
