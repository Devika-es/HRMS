using MediatR;
using Microsoft.EntityFrameworkCore;
using Talent.Application.Interfaces;

namespace Talent.Application.UseCases.Candidates.Queries.GetMyApplications;

public record MyApplicationDto(
    Guid CandidateId,
    Guid JobId,
    string JobTitle,
    string FullName,
    string Email,
    string Stage,
    Guid? OfferId,
    string? OfferStatus,
    decimal? OfferedCTC,
    DateTime? JoiningDate,
    DateTime AppliedAt
);

public record GetMyApplicationsQuery(string Email) : IRequest<List<MyApplicationDto>>;

public class GetMyApplicationsQueryHandler : IRequestHandler<GetMyApplicationsQuery, List<MyApplicationDto>>
{
    private readonly ITalentDbContext _context;

    public GetMyApplicationsQueryHandler(ITalentDbContext context)
    {
        _context = context;
    }

    public async Task<List<MyApplicationDto>> Handle(GetMyApplicationsQuery request, CancellationToken cancellationToken)
    {
        var email = request.Email.Trim().ToLower();
        var candidates = await _context.Candidates
            .Include(c => c.Job)
            .Include(c => c.Offer)
            .Where(c => c.Email.ToLower() == email && !c.IsDeleted)
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        return candidates
            .GroupBy(c => c.JobId)
            .Select(g => g.OrderByDescending(c => c.CreatedAt).First())
            .Select(c => new MyApplicationDto(
                c.Id,
                c.JobId,
                c.Job?.Title ?? "Applied role",
                c.FullName,
                c.Email,
                c.Stage.ToString(),
                c.OfferId,
                c.Offer?.Status.ToString(),
                c.Offer?.OfferedCTC,
                c.Offer?.JoiningDate,
                c.CreatedAt
            ))
            .ToList();
    }
}
