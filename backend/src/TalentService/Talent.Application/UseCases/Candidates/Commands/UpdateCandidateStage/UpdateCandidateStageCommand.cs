using HRMS.Messaging.Events;
using MassTransit;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Talent.Application.Common;
using Talent.Application.Interfaces;
using Talent.Domain.Entities;

namespace Talent.Application.UseCases.Candidates.Commands.UpdateCandidateStage;

public record UpdateCandidateStageCommand(Guid CandidateId, CandidateStage NewStage) : IRequest<ActionResponse>;

public class UpdateCandidateStageCommandHandler : IRequestHandler<UpdateCandidateStageCommand, ActionResponse>
{
    private readonly ITalentDbContext _context;
    private readonly IPublishEndpoint _publishEndpoint;

    public UpdateCandidateStageCommandHandler(ITalentDbContext context, IPublishEndpoint publishEndpoint)
    {
        _context = context;
        _publishEndpoint = publishEndpoint;
    }

    public async Task<ActionResponse> Handle(UpdateCandidateStageCommand request, CancellationToken cancellationToken)
    {
        var candidate = await _context.Candidates
            .Include(c => c.Job)
            .FirstOrDefaultAsync(c => c.Id == request.CandidateId, cancellationToken);
        if (candidate is null) return new ActionResponse(false, "Candidate not found.");

        // OfferExtended must be set via POST /offers (CreateOffer), not manually.
        // Allowing it here would leave offerId null and break the candidate's respond-to-offer flow.
        if (request.NewStage == CandidateStage.OfferExtended)
            return new ActionResponse(false, "Cannot set stage to OfferExtended directly. Use the Create Offer endpoint instead.");

        Offer? acceptedOffer = null;
        if (request.NewStage == CandidateStage.Hired)
        {
            acceptedOffer = await _context.Offers
                .Where(o => o.CandidateId == candidate.Id && o.Status == OfferStatus.Accepted && o.SignedAt != null)
                .OrderByDescending(o => o.SignedAt)
                .FirstOrDefaultAsync(cancellationToken);

            if (acceptedOffer is null)
                return new ActionResponse(false, "Cannot mark candidate as Hired without an accepted offer.");
        }

        var previousStage = candidate.Stage.ToString();
        candidate.Stage = request.NewStage;
        await _context.SaveChangesAsync(cancellationToken);

        if (request.NewStage == CandidateStage.Hired && acceptedOffer is not null)
        {
            var (firstName, lastName) = SplitName(candidate.FullName);
            await _publishEndpoint.Publish(new CandidateHiredEvent(
                candidate.Id,
                firstName,
                lastName,
                candidate.Email,
                candidate.Job?.Department ?? "General",
                candidate.Job?.Title ?? "Employee",
                acceptedOffer.OfferedCTC,
                acceptedOffer.JoiningDate,
                "Employee"),
                cancellationToken);

            return new ActionResponse(true, $"Candidate hired. Employee profile creation has been triggered for {candidate.FullName}.");
        }

        return new ActionResponse(true, $"Candidate '{candidate.FullName}' moved from {previousStage} to {request.NewStage}.");
    }

    private static (string FirstName, string LastName) SplitName(string fullName)
    {
        var parts = fullName.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
        return parts.Length switch
        {
            0 => ("Candidate", "User"),
            1 => (parts[0], "User"),
            _ => (parts[0], parts[1])
        };
    }
}
