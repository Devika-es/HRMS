using Microsoft.EntityFrameworkCore;
using Talent.Application.Interfaces;
using Talent.Domain.Entities;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Talent.Infrastructure.Persistence;

public class TalentDbContext : DbContext, ITalentDbContext
{
    public TalentDbContext(DbContextOptions<TalentDbContext> options) : base(options) { }

    public DbSet<JobRequisition> JobRequisitions { get; set; } = null!;
    public DbSet<JobPosting> JobPostings { get; set; } = null!;
    public DbSet<Candidate> Candidates { get; set; } = null!;
    public DbSet<Interview> Interviews { get; set; } = null!;
    public DbSet<Offer> Offers { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<JobRequisition>(b =>
        {
            b.ToTable("JobRequisitions");
            b.HasKey(x => x.Id);
            b.HasQueryFilter(x => !x.IsDeleted);
        });

        modelBuilder.Entity<JobPosting>(b =>
        {
            b.ToTable("JobPostings");
            b.HasKey(x => x.Id);
            b.HasQueryFilter(x => !x.IsDeleted);

            b.HasOne(x => x.Requisition)
                .WithMany()
                .HasForeignKey(x => x.RequisitionId);
        });

        modelBuilder.Entity<Candidate>(b =>
        {
            b.ToTable("Candidates");
            b.HasKey(x => x.Id);
            b.HasQueryFilter(x => !x.IsDeleted);

            b.HasOne(x => x.Job)
                .WithMany(j => j.Candidates)
                .HasForeignKey(x => x.JobId);

            // Map the Candidate.Offer navigation via Candidate.OfferId
            b.HasOne(x => x.Offer)
                .WithMany()
                .HasForeignKey(x => x.OfferId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<Interview>(b =>
        {
            b.ToTable("Interviews");
            b.HasKey(x => x.Id);
            b.HasQueryFilter(x => !x.IsDeleted);

            b.HasOne(x => x.Candidate)
                .WithMany(c => c.Interviews)
                .HasForeignKey(x => x.CandidateId);
        });

        modelBuilder.Entity<Offer>(b =>
        {
            b.ToTable("Offers");
            b.HasKey(x => x.Id);
            b.HasQueryFilter(x => !x.IsDeleted);
        });


    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        ApplyAuditInformation();
        return base.SaveChangesAsync(cancellationToken);
    }

    private void ApplyAuditInformation()
    {
        var entries = ChangeTracker.Entries()
            .Where(e => e.State == EntityState.Added || e.State == EntityState.Modified);

        foreach (var entry in entries)
        {
            var entity = entry.Entity;
            var type = entity.GetType();
            
            var createdAtProp = type.GetProperty("CreatedAt");
            var updatedAtProp = type.GetProperty("UpdatedAt");

            if (entry.State == EntityState.Added && createdAtProp != null)
            {
                createdAtProp.SetValue(entity, DateTime.UtcNow);
            }
            if (entry.State == EntityState.Modified && updatedAtProp != null)
            {
                updatedAtProp.SetValue(entity, DateTime.UtcNow);
            }
        }
    }
}
