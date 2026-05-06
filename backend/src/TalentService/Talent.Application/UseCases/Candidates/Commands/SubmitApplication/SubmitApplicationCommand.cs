using MediatR;
using Microsoft.EntityFrameworkCore;
using Talent.Application.Interfaces;
using Talent.Domain.Entities;

namespace Talent.Application.UseCases.Candidates.Commands.SubmitApplication;

public record SubmitApplicationCommand(
    Guid JobId,
    string FullName,
    string Email,
    string Mobile,
    string? SourceChannel,
    string? CVUrl
) : IRequest<ApplicationSubmittedResponse>;

public record ApplicationSubmittedResponse(Guid CandidateId, string FullName, string Email, string Stage, bool AlreadyApplied = false);

public class SubmitApplicationCommandHandler : IRequestHandler<SubmitApplicationCommand, ApplicationSubmittedResponse>
{
    private readonly ITalentDbContext _context;
    public SubmitApplicationCommandHandler(ITalentDbContext context) => _context = context;

    public async Task<ApplicationSubmittedResponse> Handle(SubmitApplicationCommand request, CancellationToken cancellationToken)
    {
        var normalizedEmail = request.Email.Trim().ToLower();
        var existing = await _context.Candidates
            .Where(c => c.JobId == request.JobId && c.Email.ToLower() == normalizedEmail && !c.IsDeleted)
            .OrderByDescending(c => c.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);

        if (existing is not null)
            return new ApplicationSubmittedResponse(existing.Id, existing.FullName, existing.Email, existing.Stage.ToString(), true);

        var candidate = new Candidate
        {
            JobId = request.JobId,
            FullName = request.FullName,
            Email = request.Email.Trim(),
            Mobile = request.Mobile,
            SourceChannel = request.SourceChannel,
            CVUrl = request.CVUrl,
            Stage = CandidateStage.Applied
        };

        _context.Candidates.Add(candidate);
        await _context.SaveChangesAsync(cancellationToken);

        return new ApplicationSubmittedResponse(candidate.Id, candidate.FullName, candidate.Email, candidate.Stage.ToString());
    }
}
