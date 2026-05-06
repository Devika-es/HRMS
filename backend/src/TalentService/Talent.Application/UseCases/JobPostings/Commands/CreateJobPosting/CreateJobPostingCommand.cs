using MediatR;
using Talent.Application.Interfaces;
using Talent.Domain.Entities;

namespace Talent.Application.UseCases.JobPostings.Commands.CreateJobPosting;

public record CreateJobPostingCommand(
    Guid? RequisitionId,
    string Title,
    string Department,
    string Description,
    string Requirements,
    string? PreferredSkills,
    DateTime? ClosingDate
) : IRequest<JobPostingCreatedResponse>;

public record JobPostingCreatedResponse(Guid JobId, string Title, string Status, DateTime? ClosingDate);

public class CreateJobPostingCommandHandler : IRequestHandler<CreateJobPostingCommand, JobPostingCreatedResponse>
{
    private readonly ITalentDbContext _context;
    public CreateJobPostingCommandHandler(ITalentDbContext context) => _context = context;

    public async Task<JobPostingCreatedResponse> Handle(CreateJobPostingCommand request, CancellationToken cancellationToken)
    {
        var jobPosting = new JobPosting
        {
            RequisitionId = request.RequisitionId,
            Title = request.Title,
            Department = request.Department,
            Description = request.Description,
            Requirements = request.Requirements,
            PreferredSkills = request.PreferredSkills,
            Status = JobStatus.Open,
            PublishedAt = DateTime.UtcNow,
            ClosingDate = request.ClosingDate
        };

        _context.JobPostings.Add(jobPosting);
        await _context.SaveChangesAsync(cancellationToken);

        if (request.RequisitionId.HasValue)
        {
            var requisition = await _context.JobRequisitions.FindAsync(request.RequisitionId.Value);
            if (requisition != null)
                requisition.Status = RequisitionStatus.Approved;
            await _context.SaveChangesAsync(cancellationToken);
        }

        return new JobPostingCreatedResponse(jobPosting.Id, jobPosting.Title, jobPosting.Status.ToString(), jobPosting.ClosingDate);
    }
}
