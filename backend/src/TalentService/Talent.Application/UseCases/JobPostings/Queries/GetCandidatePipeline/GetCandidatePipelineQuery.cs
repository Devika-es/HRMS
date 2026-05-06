using MediatR;
using Microsoft.EntityFrameworkCore;
using Talent.Application.Interfaces;
using Talent.Domain.Entities;

namespace Talent.Application.UseCases.JobPostings.Queries.GetCandidatePipeline;

public record CandidateDto(
    Guid Id,
    Guid JobId,
    string FullName,
    string Email,
    string Mobile,
    string? SourceChannel,
    string Stage,
    string? CVUrl,
    Guid? OfferId,
    string? OfferStatus,
    DateTime CreatedAt
);

/// <summary>FR-REC-03: Kanban pipeline — GET /api/v1/recruitment/jobs/{id}/pipeline (UC-08 Step 6)</summary>
public record GetCandidatePipelineQuery(Guid JobId) : IRequest<List<CandidateDto>>;

public class GetCandidatePipelineQueryHandler : IRequestHandler<GetCandidatePipelineQuery, List<CandidateDto>>
{
    private readonly ITalentDbContext _context;
    public GetCandidatePipelineQueryHandler(ITalentDbContext context) => _context = context;

    public async Task<List<CandidateDto>> Handle(GetCandidatePipelineQuery request, CancellationToken cancellationToken)
    {
        var candidates = await _context.Candidates
            .Include(c => c.Offer)
            .Where(c => c.JobId == request.JobId && !c.IsDeleted)
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        return candidates
            .GroupBy(c => c.Email.Trim().ToLower())
            .Select(g => g
                .OrderByDescending(c => StagePriority(c.Stage))
                .ThenByDescending(c => c.CreatedAt)
                .First())
            .Select(c => new CandidateDto(
            c.Id,
            c.JobId,
            c.FullName,
            c.Email,
            c.Mobile,
            c.SourceChannel,
            c.Stage.ToString(),
            c.CVUrl,
            c.OfferId,
            c.Offer?.Status.ToString(),
            c.CreatedAt
        )).ToList();
    }

    private static int StagePriority(CandidateStage stage) => stage switch
    {
        CandidateStage.Hired => 8,
        CandidateStage.OfferAccepted => 7,
        CandidateStage.OfferExtended => 6,
        CandidateStage.Interview => 5,
        CandidateStage.Screened => 4,
        CandidateStage.Applied => 3,
        CandidateStage.OfferDeclined => 2,
        CandidateStage.Rejected => 1,
        _ => 0
    };
}
