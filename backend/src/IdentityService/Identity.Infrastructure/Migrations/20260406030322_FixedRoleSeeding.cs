using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Identity.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class FixedRoleSeeding : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsMfaEnabled",
                table: "Users",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "MfaSecret",
                table: "Users",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.InsertData(
                table: "Roles",
                columns: new[] { "Id", "ConcurrencyStamp", "Name", "NormalizedName" },
                values: new object[,]
                {
                    { new Guid("8d04dce2-969a-435d-bba4-df3f325983dc"), "0ef60396-7e2d-4a7a-b9ee-d2c760b2f646", "SuperAdmin", "SUPERADMIN" },
                    { new Guid("a2f8c1d3-5e7b-4a9f-8c2d-6b3e9f1a4c7e"), "f59dc048-6bc4-4ee6-9d13-be96b73a6654", "HRManager", "HRMANAGER" },
                    { new Guid("a7c4e1f8-5d2b-4c9a-3e6f-1b8d5a2c7e4f"), "ddea1bda-fe7b-4537-9c3b-937eb258ba59", "Employee", "EMPLOYEE" },
                    { new Guid("b1c2d3e4-f5a6-7890-abcd-ef1234567890"), "c1d2e3f4-a5b6-7890-abcd-ef1234567891", "Candidate", "CANDIDATE" },
                    { new Guid("e9c2f5a1-7b4d-4e8f-a2c6-3d1b9e5f2a8c"), "aa29bb4c-85e4-4a52-bf3a-f8c7a79e73fc", "RecruitmentManager", "RECRUITMENTMANAGER" },
                    { new Guid("f1a4c7e2-3b6d-4f9a-8e1c-5d2b7f3a6c9e"), "e053fbf3-a555-49f3-99ad-a2b1a3d8c0a3", "PayrollAdmin", "PAYROLLADMIN" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "Roles",
                keyColumn: "Id",
                keyValue: new Guid("8d04dce2-969a-435d-bba4-df3f325983dc"));

            migrationBuilder.DeleteData(
                table: "Roles",
                keyColumn: "Id",
                keyValue: new Guid("a2f8c1d3-5e7b-4a9f-8c2d-6b3e9f1a4c7e"));

            migrationBuilder.DeleteData(
                table: "Roles",
                keyColumn: "Id",
                keyValue: new Guid("a7c4e1f8-5d2b-4c9a-3e6f-1b8d5a2c7e4f"));

            migrationBuilder.DeleteData(
                table: "Roles",
                keyColumn: "Id",
                keyValue: new Guid("b1c2d3e4-f5a6-7890-abcd-ef1234567890"));

            migrationBuilder.DeleteData(
                table: "Roles",
                keyColumn: "Id",
                keyValue: new Guid("e9c2f5a1-7b4d-4e8f-a2c6-3d1b9e5f2a8c"));

            migrationBuilder.DeleteData(
                table: "Roles",
                keyColumn: "Id",
                keyValue: new Guid("f1a4c7e2-3b6d-4f9a-8e1c-5d2b7f3a6c9e"));

            migrationBuilder.DropColumn(
                name: "IsMfaEnabled",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "MfaSecret",
                table: "Users");
        }
    }
}
