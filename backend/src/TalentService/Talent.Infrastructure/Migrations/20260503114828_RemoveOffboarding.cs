using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Talent.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RemoveOffboarding : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "OffboardingRecords");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "OffboardingRecords",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    EmployeeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ExitInterviewFeedback = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ExitType = table.Column<int>(type: "int", nullable: false),
                    ExperienceLetterUrl = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    FnFAmount = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    FnFStatus = table.Column<int>(type: "int", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    LastWorkingDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    NoticePeriodDays = table.Column<int>(type: "int", nullable: false),
                    RelievingLetterUrl = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ResignationDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OffboardingRecords", x => x.Id);
                });
        }
    }
}
