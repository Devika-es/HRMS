using Identity.Domain.Entities;
using Identity.Application.Interfaces;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;

namespace Identity.Infrastructure.Persistence;

public class IdentityDbContext : IdentityDbContext<User, Role, Guid,
    Microsoft.AspNetCore.Identity.IdentityUserClaim<Guid>, UserRole,
    Microsoft.AspNetCore.Identity.IdentityUserLogin<Guid>,
    Microsoft.AspNetCore.Identity.IdentityRoleClaim<Guid>,
    Microsoft.AspNetCore.Identity.IdentityUserToken<Guid>>
{
    private readonly ICurrentUserService _currentUserService;

    public IdentityDbContext(DbContextOptions<IdentityDbContext> options, ICurrentUserService currentUserService) : base(options)
    {
        _currentUserService = currentUserService;
    }

    public DbSet<RefreshToken> RefreshTokens { get; set; } = null!;
    public DbSet<OAuthProvider> OAuthProviders { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<User>(b =>
        {
            b.ToTable("Users");
            b.HasQueryFilter(u => !u.IsDeleted);

            b.HasMany(e => e.UserRoles)
                .WithOne(e => e.User)
                .HasForeignKey(ur => ur.UserId)
                .IsRequired();

            b.HasMany(e => e.RefreshTokens)
                .WithOne(e => e.User)
                .HasForeignKey(e => e.UserId)
                .IsRequired();

            b.HasMany(e => e.OAuthProviders)
                .WithOne(e => e.User)
                .HasForeignKey(e => e.UserId)
                .IsRequired();
        });

        builder.Entity<Role>(b =>
        {
            b.ToTable("Roles");
            b.HasMany(e => e.UserRoles)
                .WithOne(e => e.Role)
                .HasForeignKey(ur => ur.RoleId)
                .IsRequired();
        });

        builder.Entity<UserRole>(b =>
        {
            b.ToTable("UserRoles");
        });

        builder.Entity<RefreshToken>(b =>
        {
            b.ToTable("RefreshTokens");
            b.HasKey(e => e.Id);
        });

        builder.Entity<OAuthProvider>(b =>
        {
            b.ToTable("OAuthProviders");
            b.HasKey(e => e.Id);
        });

        // Seed roles — Fixed GUIDs for stable migrations
        // SuperAdmin & HRManager removed. SystemAdmin is top-level admin, Manager replaces HRManager.
        var roles = new[]
        {
            new Role { Id = new Guid("8d04dce2-969a-435d-bba4-df3f325983dc"), ConcurrencyStamp = "0ef60396-7e2d-4a7a-b9ee-d2c760b2f646", Name = HRMS.Shared.Constants.Roles.SystemAdmin,         NormalizedName = HRMS.Shared.Constants.Roles.SystemAdmin.ToUpper() },
            new Role { Id = new Guid("a2f8c1d3-5e7b-4a9f-8c2d-6b3e9f1a4c7e"), ConcurrencyStamp = "f59dc048-6bc4-4ee6-9d13-be96b73a6654", Name = HRMS.Shared.Constants.Roles.Manager,             NormalizedName = HRMS.Shared.Constants.Roles.Manager.ToUpper() },
            new Role { Id = new Guid("f1a4c7e2-3b6d-4f9a-8e1c-5d2b7f3a6c9e"), ConcurrencyStamp = "e053fbf3-a555-49f3-99ad-a2b1a3d8c0a3", Name = HRMS.Shared.Constants.Roles.PayrollAdmin,        NormalizedName = HRMS.Shared.Constants.Roles.PayrollAdmin.ToUpper() },
            new Role { Id = new Guid("e9c2f5a1-7b4d-4e8f-a2c6-3d1b9e5f2a8c"), ConcurrencyStamp = "aa29bb4c-85e4-4a52-bf3a-f8c7a79e73fc", Name = HRMS.Shared.Constants.Roles.RecruitmentManager, NormalizedName = HRMS.Shared.Constants.Roles.RecruitmentManager.ToUpper() },
            new Role { Id = new Guid("a7c4e1f8-5d2b-4c9a-3e6f-1b8d5a2c7e4f"), ConcurrencyStamp = "ddea1bda-fe7b-4537-9c3b-937eb258ba59", Name = HRMS.Shared.Constants.Roles.Employee,             NormalizedName = HRMS.Shared.Constants.Roles.Employee.ToUpper() },
            new Role { Id = new Guid("b1c2d3e4-f5a6-7890-abcd-ef1234567890"), ConcurrencyStamp = "c1d2e3f4-a5b6-7890-abcd-ef1234567891", Name = HRMS.Shared.Constants.Roles.Candidate,            NormalizedName = HRMS.Shared.Constants.Roles.Candidate.ToUpper() }
        };

        builder.Entity<Role>().HasData(roles);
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
        var entries = ChangeTracker.Entries<User>()
            .Where(e => e.State == EntityState.Added || e.State == EntityState.Modified);

        string? currentUser = _currentUserService.Email ?? "System";

        foreach (var entry in entries)
        {
            if (entry.State == EntityState.Added)
            {
                entry.Entity.CreatedAt = DateTime.UtcNow;
                entry.Entity.CreatedBy = currentUser;
            }
            if (entry.State == EntityState.Modified)
            {
                entry.Entity.UpdatedAt = DateTime.UtcNow;
                entry.Entity.UpdatedBy = currentUser;
            }
        }
    }
}
