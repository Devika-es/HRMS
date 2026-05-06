using Microsoft.EntityFrameworkCore;
using Talent.Domain.Entities;
using System.Threading;
using System.Threading.Tasks;

namespace Talent.Application.Interfaces;

public interface ITalentDbContext
{
    DbSet<JobRequisition> JobRequisitions { get; }
    DbSet<JobPosting> JobPostings { get; }
    DbSet<Candidate> Candidates { get; }
    DbSet<Interview> Interviews { get; }
    DbSet<Offer> Offers { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
