using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Workforce.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddEmployeeEmailToLeaveRequest : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "EmployeeEmail",
                table: "LeaveRequests",
                type: "nvarchar(max)",
                nullable: true);

            // Back-fill: copy CreatedBy (which stores the applicant's email) into EmployeeEmail
            // for all existing rows that don't have it yet.
            migrationBuilder.Sql(
                "UPDATE [LeaveRequests] SET [EmployeeEmail] = [CreatedBy] WHERE [EmployeeEmail] IS NULL AND [CreatedBy] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "EmployeeEmail",
                table: "LeaveRequests");
        }
    }
}
