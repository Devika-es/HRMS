using Microsoft.EntityFrameworkCore;
using Workforce.Application.Interfaces;
using Workforce.Domain.Entities;
using System.Threading;
using System.Threading.Tasks;
using System.Linq;

namespace Workforce.Infrastructure.Persistence;

public class WorkforceDbContext : DbContext, IWorkforceDbContext
{
    private readonly ICurrentUserService _currentUserService;
    public WorkforceDbContext(DbContextOptions<WorkforceDbContext> options, ICurrentUserService currentUserService) : base(options)
    {
        _currentUserService = currentUserService;
    }

    public DbSet<Shift> Shifts { get; set; }
    public DbSet<AttendanceRecord> AttendanceRecords { get; set; }
    public DbSet<LeaveRequest> LeaveRequests { get; set; }
    public DbSet<LeaveBalance> LeaveBalances { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        
        modelBuilder.Entity<Shift>().HasKey(s => s.Id);
        
        modelBuilder.Entity<AttendanceRecord>()
            .HasOne(a => a.Shift)
            .WithMany(s => s.AttendanceRecords)
            .HasForeignKey(a => a.ShiftId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<LeaveRequest>().HasKey(l => l.Id);
        modelBuilder.Entity<LeaveBalance>().ToTable("LeaveBalances");
    }

    public override int SaveChanges()
    {
        ApplyAuditInformation();
        return base.SaveChanges();
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        ApplyAuditInformation();
        return base.SaveChangesAsync(cancellationToken);
    }

    private void ApplyAuditInformation()
    {
        var entries = ChangeTracker.Entries<LeaveRequest>()
            .Concat(ChangeTracker.Entries<AttendanceRecord>().Cast<Microsoft.EntityFrameworkCore.ChangeTracking.EntityEntry>())
            .Where(e => e.State == EntityState.Added || e.State == EntityState.Modified);

        string? currentUser = _currentUserService.Email ?? "System";

        foreach (var entry in entries)
        {
            var createdAtProp = entry.Metadata.FindProperty("CreatedAt");
            var createdByProp = entry.Metadata.FindProperty("CreatedBy");
            var updatedAtProp = entry.Metadata.FindProperty("UpdatedAt");
            var updatedByProp = entry.Metadata.FindProperty("UpdatedBy");

            if (entry.State == EntityState.Added)
            {
                if (createdAtProp != null) entry.Property("CreatedAt").CurrentValue = DateTime.UtcNow;
                if (createdByProp != null) entry.Property("CreatedBy").CurrentValue = currentUser;
            }
            if (entry.State == EntityState.Modified)
            {
                if (updatedAtProp != null) entry.Property("UpdatedAt").CurrentValue = DateTime.UtcNow;
                if (updatedByProp != null) entry.Property("UpdatedBy").CurrentValue = currentUser;
            }
        }
    }
}
