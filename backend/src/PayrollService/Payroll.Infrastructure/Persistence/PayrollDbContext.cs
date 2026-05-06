using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Payroll.Application.Interfaces;
using Payroll.Domain.Entities;
using Payroll.Infrastructure.Sagas;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Payroll.Infrastructure.Persistence;

public class PayrollDbContext : DbContext, IPayrollDbContext
{
    public PayrollDbContext(DbContextOptions<PayrollDbContext> options) : base(options) { }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        // Suppress the PendingModelChangesWarning — migrations are written manually
        // and the model snapshot may lag behind intentionally during development.
        optionsBuilder.ConfigureWarnings(w =>
            w.Ignore(RelationalEventId.PendingModelChangesWarning));
    }

    public DbSet<SalaryComponent> SalaryComponents { get; set; } = null!;
    public DbSet<SalaryStructure> SalaryStructures { get; set; } = null!;
    public DbSet<EmployeeSalaryAssignment> EmployeeSalaryAssignments { get; set; } = null!;
    public DbSet<PayrollRun> PayrollRuns { get; set; } = null!;
    public DbSet<EmployeePayrollDetail> EmployeePayrollDetails { get; set; } = null!;
    public DbSet<PayrollLineItem> PayrollLineItems { get; set; } = null!;
    public DbSet<PayrollSagaState> PayrollSagaStates { get; set; } = null!;
    public DbSet<LeaveLopRecord> LeaveLopRecords { get; set; } = null!;
    public DbSet<PayrollEmployeeSnapshot> EmployeeSnapshots { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<SalaryComponent>(b =>
        {
            b.ToTable("SalaryComponents");
            b.HasKey(x => x.Id);
            b.HasQueryFilter(x => !x.IsDeleted);
        });

        modelBuilder.Entity<SalaryStructure>(b =>
        {
            b.ToTable("SalaryStructures");
            b.HasKey(x => x.Id);
            b.HasQueryFilter(x => !x.IsDeleted);
        });

        modelBuilder.Entity<EmployeeSalaryAssignment>(b =>
        {
            b.ToTable("EmployeeSalaryAssignments");
            b.HasKey(x => x.Id);
            b.HasQueryFilter(x => !x.IsDeleted);
            b.HasOne(x => x.Structure)
                .WithMany()
                .HasForeignKey(x => x.StructureId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<PayrollRun>(b =>
        {
            b.ToTable("PayrollRuns");
            b.HasKey(x => x.Id);
            b.HasQueryFilter(x => !x.IsDeleted);
            b.Property(x => x.Period).HasMaxLength(10);
            b.Property(x => x.PayGroup).HasMaxLength(100);
            b.HasIndex(x => new { x.Period, x.PayGroup })
                .IsUnique()
                .HasFilter("[IsDeleted] = 0")
                .HasDatabaseName("IX_PayrollRuns_Period_PayGroup_Unique");
        });

        modelBuilder.Entity<EmployeePayrollDetail>(b =>
        {
            b.ToTable("EmployeePayrollDetails");
            b.HasKey(x => x.Id);
            b.HasQueryFilter(x => !x.IsDeleted);
            b.HasIndex(x => new { x.RunId, x.EmployeeId })
                .IsUnique()
                .HasFilter("[IsDeleted] = 0")
                .HasDatabaseName("IX_EmployeePayrollDetails_RunId_EmployeeId");

            b.HasOne(x => x.Run)
                .WithMany(r => r.Details)
                .HasForeignKey(x => x.RunId);
        });

        modelBuilder.Entity<PayrollLineItem>(b =>
        {
            b.ToTable("PayrollLineItems");
            b.HasKey(x => x.Id);
            b.HasQueryFilter(x => !x.IsDeleted);

            b.HasOne(x => x.Detail)
                .WithMany(d => d.LineItems)
                .HasForeignKey(x => x.DetailId);
        });

        modelBuilder.Entity<LeaveLopRecord>(b =>
        {
            b.ToTable("LeaveLopRecords");
            b.HasKey(x => x.Id);
            b.Property(x => x.Period).HasMaxLength(10);
            b.Property(x => x.LeaveType).HasMaxLength(20);
            b.HasIndex(x => new { x.EmployeeId, x.Period });
        });

        modelBuilder.Entity<PayrollEmployeeSnapshot>(b =>
        {
            b.ToTable("PayrollEmployeeSnapshots");
            b.HasKey(x => x.EmployeeId);
            b.Property(x => x.EmployeeCode).HasMaxLength(50);
            b.Property(x => x.FullName).HasMaxLength(200);
            b.Property(x => x.Email).HasMaxLength(200);
            b.Property(x => x.Department).HasMaxLength(100);
        });

        // Saga state table
        modelBuilder.Entity<PayrollSagaState>(b =>
        {
            b.ToTable("PayrollSagaStates");
            b.HasKey(x => x.CorrelationId);
            b.Property(x => x.CurrentState).HasMaxLength(64);
            b.Property(x => x.Period).HasMaxLength(10);
            b.Property(x => x.PayGroup).HasMaxLength(100);
            b.Property(x => x.FailureReason).HasMaxLength(500);
            b.Property(x => x.RowVersion).IsRowVersion();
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
                createdAtProp.SetValue(entity, DateTime.UtcNow);

            if (entry.State == EntityState.Modified && updatedAtProp != null)
                updatedAtProp.SetValue(entity, DateTime.UtcNow);
        }
    }
}
