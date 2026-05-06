using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Payroll.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddStructureRelationship : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_EmployeeSalaryAssignments_SalaryStructures_StructureId",
                table: "EmployeeSalaryAssignments");

            migrationBuilder.AddColumn<byte[]>(
                name: "RowVersion",
                table: "PayrollSagaStates",
                type: "rowversion",
                rowVersion: true,
                nullable: true);

            migrationBuilder.AddForeignKey(
                name: "FK_EmployeeSalaryAssignments_SalaryStructures_StructureId",
                table: "EmployeeSalaryAssignments",
                column: "StructureId",
                principalTable: "SalaryStructures",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_EmployeeSalaryAssignments_SalaryStructures_StructureId",
                table: "EmployeeSalaryAssignments");

            migrationBuilder.DropColumn(
                name: "RowVersion",
                table: "PayrollSagaStates");

            migrationBuilder.AddForeignKey(
                name: "FK_EmployeeSalaryAssignments_SalaryStructures_StructureId",
                table: "EmployeeSalaryAssignments",
                column: "StructureId",
                principalTable: "SalaryStructures",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
