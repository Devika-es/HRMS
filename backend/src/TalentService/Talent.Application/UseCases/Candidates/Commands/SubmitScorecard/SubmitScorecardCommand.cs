using Talent.Application.Common;
using MediatR;
using Talent.Application.Interfaces;
using Talent.Domain.Entities;

namespace Talent.Application.UseCases.Candidates.Commands.SubmitScorecard;

public record SubmitScorecardCommand(Guid InterviewId, string Scorecard, string? Feedback) : IRequest<ActionResponse>;

public class SubmitScorecardCommandHandler : IRequestHandler<SubmitScorecardCommand, ActionResponse>
{
    private readonly ITalentDbContext _context;
    public SubmitScorecardCommandHandler(ITalentDbContext context) => _context = context;

    public async Task<ActionResponse> Handle(SubmitScorecardCommand request, CancellationToken cancellationToken)
    {
        var interview = await _context.Interviews.FindAsync(request.InterviewId);
        if (interview is null) return new ActionResponse(false, "Interview not found.");

        interview.Scorecard = request.Scorecard;
        interview.Feedback = request.Feedback;
        interview.Status = InterviewStatus.Completed;
        await _context.SaveChangesAsync(cancellationToken);

        return new ActionResponse(true, $"Scorecard submitted. Interview marked as Completed.");
    }
}

