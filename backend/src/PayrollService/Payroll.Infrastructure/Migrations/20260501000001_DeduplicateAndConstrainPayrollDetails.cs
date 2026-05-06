using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Payroll.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class DeduplicateAndConstrainPayrollDetails : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // ── Step 1: Remove duplicate rows, keeping the most recent per (RunId, EmployeeId) ──
            migrationBuilder.Sql(@"
                WITH CTE AS (
                    SELECT *,
                           ROW_NUMBER() OVER (
                               PARTITION BY RunId, EmployeeId
                               ORDER BY CreatedAt DESC
                           ) AS rn
                    FROM EmployeePayrollDetails
                    WHERE IsDeleted = 0
                )
                DELETE FROM CTE WHERE rn > 1;
            ");

            // ── Step 2: Recalculate PayrollRun totals from the deduplicated rows ──
            migrationBuilder.Sql(@"
                UPDATE pr
                SET    pr.TotalGross       = agg.TotalGross,
                       pr.TotalDeductions  = agg.TotalDeductions,
                       pr.TotalNet         = agg.TotalNet,
                       pr.EmployeeCount    = agg.EmployeeCount
                FROM   PayrollRuns pr
                INNER JOIN (
                    SELECT RunId,
                           SUM(GrossSalary)     AS TotalGross,
                           SUM(TotalDeductions) AS TotalDeductions,
                           SUM(NetPay)          AS TotalNet,
                           COUNT(*)             AS EmployeeCount
                    FROM   EmployeePayrollDetails
                    WHERE  IsDeleted = 0
                    GROUP BY RunId
                ) agg ON pr.Id = agg.RunId;
            ");

            // ── Step 3: Add unique constraint to prevent future duplicates ──────
            migrationBuilder.CreateIndex(
                name: "IX_EmployeePayrollDetails_RunId_EmployeeId",
                table: "EmployeePayrollDetails",
                columns: new[] { "RunId", "EmployeeId" },
                unique: true,
                filter: "[IsDeleted] = 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_EmployeePayrollDetails_RunId_EmployeeId",
                table: "EmployeePayrollDetails");
        }
    }
}
