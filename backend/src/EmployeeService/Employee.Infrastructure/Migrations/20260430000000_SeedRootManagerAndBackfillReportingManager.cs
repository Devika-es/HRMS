using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Employee.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class SeedRootManagerAndBackfillReportingManager : Migration
    {
        // Well-known stable GUID for the System Admin root employee.
        // Using a fixed GUID so re-running on a wiped DB always produces the same root node.
        private static readonly Guid RootId = new("00000000-0000-0000-0000-000000000001");

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // ── Step 1: Ensure the root System Admin employee exists ──────────
            // INSERT only if the row doesn't already exist (idempotent).
            migrationBuilder.Sql($"""
                IF NOT EXISTS (SELECT 1 FROM [Employees] WHERE [Id] = '{RootId}')
                BEGIN
                    INSERT INTO [Employees] (
                        [Id], [EmployeeCode], [FirstName], [LastName],
                        [Email], [Phone], [Department], [Designation],
                        [Branch], [EmploymentType], [Gender],
                        [JoiningDate], [Status],
                        [IsDeleted], [IsOnboardingComplete], [IsOffboardingComplete],
                        [CreatedAt],
                        [ReportingManagerId]
                    ) VALUES (
                        '{RootId}', 'EMP-ROOT-0001', 'System', 'Administrator',
                        'sysadmin@company.com', '0000000000', 'Administration', 'System Administrator',
                        'HQ', 'Full-time', 'Other',
                        GETUTCDATE(), 'Active',
                        0, 1, 0,
                        GETUTCDATE(),
                        '{RootId}'   -- self-referencing: root reports to itself
                    )
                END
                """);

            // ── Step 2: Point all NULL ReportingManagerId rows to the root ───
            // Excludes the root itself (already set above).
            migrationBuilder.Sql($"""
                UPDATE [Employees]
                SET    [ReportingManagerId] = '{RootId}'
                WHERE  [ReportingManagerId] IS NULL
                  AND  [Id] <> '{RootId}'
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Revert: set all employees (except root) back to NULL
            migrationBuilder.Sql($"""
                UPDATE [Employees]
                SET    [ReportingManagerId] = NULL
                WHERE  [ReportingManagerId] = '{RootId}'
                  AND  [Id] <> '{RootId}'
                """);

            // Remove the root employee only if it was seeded by this migration
            migrationBuilder.Sql($"""
                DELETE FROM [Employees]
                WHERE [Id] = '{RootId}'
                  AND [EmployeeCode] = 'EMP-ROOT-0001'
                """);
        }
    }
}
