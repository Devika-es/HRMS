using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Payroll.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddUniqueIndexPayrollRunPeriod : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // ── Step 1: Shrink Period/PayGroup from nvarchar(max) to bounded types
            // so they can be used as index key columns (nvarchar(max) is not indexable)
            migrationBuilder.AlterColumn<string>(
                name: "Period",
                table: "PayrollRuns",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "PayGroup",
                table: "PayrollRuns",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            // ── Step 2: Remove duplicate PayrollRuns for the same Period+PayGroup ─────
            // Keep only the most recent run per (Period, PayGroup)
            migrationBuilder.Sql(@"
                WITH CTE AS (
                    SELECT *,
                           ROW_NUMBER() OVER (
                               PARTITION BY Period, PayGroup
                               ORDER BY CreatedAt DESC
                           ) AS rn
                    FROM PayrollRuns
                    WHERE IsDeleted = 0
                )
                DELETE FROM CTE WHERE rn > 1;
            ");

            // ── Step 3: Add unique constraint: one active run per Period+PayGroup ─────
            migrationBuilder.CreateIndex(
                name: "IX_PayrollRuns_Period_PayGroup_Unique",
                table: "PayrollRuns",
                columns: new[] { "Period", "PayGroup" },
                unique: true,
                filter: "[IsDeleted] = 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_PayrollRuns_Period_PayGroup_Unique",
                table: "PayrollRuns");
        }
    }
}
