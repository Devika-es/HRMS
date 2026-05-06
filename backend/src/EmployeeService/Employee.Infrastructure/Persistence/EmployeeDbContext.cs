using Employee.Domain.Entities;
using Employee.Application.Interfaces;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;

namespace Employee.Infrastructure.Persistence;

public class EmployeeDbContext : DbContext, IEmployeeDbContext
{
    public EmployeeDbContext(DbContextOptions<EmployeeDbContext> options) : base(options) { }

    public DbSet<EmployeeProfile> Employees { get; set; } = null!;
    public DbSet<EmergencyContact> EmergencyContacts { get; set; } = null!;
    public DbSet<EmployeeDocument> EmployeeDocuments { get; set; } = null!;
    public DbSet<EmploymentHistory> EmploymentHistories { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // ── EmployeeProfile ──────────────────────────────────────────────────
        modelBuilder.Entity<EmployeeProfile>(b =>
        {
            b.ToTable("Employees");
            b.HasKey(e => e.Id);

            // Soft delete global filter
            b.HasQueryFilter(e => !e.IsDeleted);

            b.HasIndex(e => e.EmployeeCode).IsUnique().HasFilter("[IsDeleted] = 0");
            b.HasIndex(e => e.Email).IsUnique().HasFilter("[IsDeleted] = 0");
            b.HasIndex(e => e.UserId).IsUnique().HasFilter("[UserId] IS NOT NULL AND [IsDeleted] = 0");

            b.Property(e => e.GovernmentId).HasMaxLength(500); // stores encrypted value
            b.Property(e => e.SourceType).HasMaxLength(32).HasDefaultValue(EmployeeSourceType.DirectHire);

            // Self-referencing org chart — FR-EMP-06
            b.HasOne(e => e.ReportingManager)
                .WithMany(m => m.Subordinates)
                .HasForeignKey(e => e.ReportingManagerId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.Restrict);

            b.HasMany(e => e.EmergencyContacts)
                .WithOne(c => c.Employee)
                .HasForeignKey(c => c.EmployeeId)
                .OnDelete(DeleteBehavior.Cascade);

            b.HasMany(e => e.Documents)
                .WithOne(d => d.Employee)
                .HasForeignKey(d => d.EmployeeId)
                .OnDelete(DeleteBehavior.Cascade);

            b.HasMany(e => e.EmploymentHistories)
                .WithOne(h => h.Employee)
                .HasForeignKey(h => h.EmployeeId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // ── EmergencyContact ─────────────────────────────────────────────────
        modelBuilder.Entity<EmergencyContact>(b =>
        {
            b.ToTable("EmergencyContacts");
            b.HasKey(c => c.Id);
        });

        // ── EmployeeDocument ─────────────────────────────────────────────────
        modelBuilder.Entity<EmployeeDocument>(b =>
        {
            b.ToTable("EmployeeDocuments");
            b.HasKey(d => d.Id);
        });

        // ── EmploymentHistory ────────────────────────────────────────────────
        modelBuilder.Entity<EmploymentHistory>(b =>
        {
            b.ToTable("EmploymentHistories");
            b.HasKey(h => h.Id);
        });
    }

    public override int SaveChanges()
    {
        ApplyAuditInformation();
        return base.SaveChanges();
    }

    public override System.Threading.Tasks.Task<int> SaveChangesAsync(System.Threading.CancellationToken cancellationToken = default)
    {
        ApplyAuditInformation();
        return base.SaveChangesAsync(cancellationToken);
    }

    private void ApplyAuditInformation()
    {
        var entries = ChangeTracker.Entries<EmployeeProfile>()
            .Where(e => e.State == EntityState.Added || e.State == EntityState.Modified);

        foreach (var entry in entries)
        {
            if (entry.State == EntityState.Added)
            {
                entry.Entity.CreatedAt = DateTime.UtcNow;
            }
            if (entry.State == EntityState.Modified)
            {
                entry.Entity.UpdatedAt = DateTime.UtcNow;
            }
        }
    }
}
