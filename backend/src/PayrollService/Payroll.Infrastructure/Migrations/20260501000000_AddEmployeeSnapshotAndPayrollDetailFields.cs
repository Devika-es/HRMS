using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Payroll.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddEmployeeSnapshotAndPayrollDetailFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // ── Add snapshot columns to EmployeePayrollDetails ────────────────
            migrationBuilder.AddColumn<string>(
                name: "EmployeeCode",
                table: "EmployeePayrollDetails",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EmployeeFullName",
                table: "EmployeePayrollDetails",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            // ── Create PayrollEmployeeSnapshots table ─────────────────────────
            migrationBuilder.CreateTable(
                name: "PayrollEmployeeSnapshots",
                columns: table => new
                {
                    EmployeeId   = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmployeeCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    FullName     = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Email        = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Department   = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    CreatedAt    = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt    = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PayrollEmployeeSnapshots", x => x.EmployeeId);
                });

            // ── Back-fill existing EmployeePayrollDetails from EmployeeSalaryAssignments ──
            // We don't have names in the Payroll DB yet — set a placeholder so rows
            // never show blank. Future runs will populate from the snapshot table.
            migrationBuilder.Sql(@"
                UPDATE epd
                SET    epd.EmployeeCode     = CAST(epd.EmployeeId AS nvarchar(50)),
                       epd.EmployeeFullName = 'Employee (name pending sync)'
                FROM   EmployeePayrollDetails epd
                WHERE  epd.EmployeeCode IS NULL
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "PayrollEmployeeSnapshots");

            migrationBuilder.DropColumn(name: "EmployeeCode",     table: "EmployeePayrollDetails");
            migrationBuilder.DropColumn(name: "EmployeeFullName", table: "EmployeePayrollDetails");
        }
    }
}
