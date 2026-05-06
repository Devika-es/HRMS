using MediatR;
using Talent.Application.Interfaces;
using Talent.Domain.Entities;

namespace Talent.Application.UseCases.Candidates.Commands.ScheduleInterview;

public record ScheduleInterviewCommand(
    Guid CandidateId,
    string Type,
    DateTime ScheduledAt,
    Guid InterviewerId
) : IRequest<InterviewScheduledResponse>;

public record InterviewScheduledResponse(Guid InterviewId, Guid CandidateId, string Type, DateTime ScheduledAt, string Status);

public class ScheduleInterviewCommandHandler : IRequestHandler<ScheduleInterviewCommand, InterviewScheduledResponse>
{
    private readonly ITalentDbContext _context;
    public ScheduleInterviewCommandHandler(ITalentDbContext context) => _context = context;

    public async Task<InterviewScheduledResponse> Handle(ScheduleInterviewCommand request, CancellationToken cancellationToken)
    {
        var interview = new Interview
        {
            CandidateId = request.CandidateId,
            Type = request.Type,
            ScheduledAt = request.ScheduledAt,
            InterviewerId = request.InterviewerId,
            Status = InterviewStatus.Scheduled
        };

        _context.Interviews.Add(interview);
        await _context.SaveChangesAsync(cancellationToken);

        return new InterviewScheduledResponse(interview.Id, interview.CandidateId, interview.Type, interview.ScheduledAt, interview.Status.ToString());
    }
}
