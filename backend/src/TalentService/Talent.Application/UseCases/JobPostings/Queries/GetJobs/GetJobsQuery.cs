using MediatR;
using Microsoft.EntityFrameworkCore;
using Talent.Application.Interfaces;

namespace Talent.Application.UseCases.JobPostings.Queries.GetJobs;

public record JobSummary(
    Guid JobId,
    string Title,
    string Description,
    string Requirements,
    string? PreferredSkills,
    string Status,
    DateTime? ClosingDate,
    int TotalApplicants
);

public record GetJobsQuery() : IRequest<List<JobSummary>>;

public class GetJobsQueryHandler : IRequestHandler<GetJobsQuery, List<JobSummary>>
{
    private readonly ITalentDbContext _context;
    public GetJobsQueryHandler(ITalentDbContext context) => _context = context;

    public async Task<List<JobSummary>> Handle(GetJobsQuery request, CancellationToken cancellationToken)
        => await _context.JobPostings
            .Where(x => !x.IsDeleted)
            .Select(j => new JobSummary(
                j.Id,
                j.Title,
                j.Description,
                j.Requirements,
                j.PreferredSkills,
                j.Status.ToString(),
                j.ClosingDate,
                j.Candidates.Count(c => !c.IsDeleted)
            ))
            .ToListAsync(cancellationToken);
}
