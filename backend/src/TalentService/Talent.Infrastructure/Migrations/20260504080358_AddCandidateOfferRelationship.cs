using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Talent.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddCandidateOfferRelationship : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Candidates_Offers_OfferId1",
                table: "Candidates");

            migrationBuilder.DropIndex(
                name: "IX_Candidates_OfferId1",
                table: "Candidates");

            migrationBuilder.DropColumn(
                name: "OfferId1",
                table: "Candidates");

            migrationBuilder.CreateIndex(
                name: "IX_Candidates_OfferId",
                table: "Candidates",
                column: "OfferId");

            migrationBuilder.AddForeignKey(
                name: "FK_Candidates_Offers_OfferId",
                table: "Candidates",
                column: "OfferId",
                principalTable: "Offers",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Candidates_Offers_OfferId",
                table: "Candidates");

            migrationBuilder.DropIndex(
                name: "IX_Candidates_OfferId",
                table: "Candidates");

            migrationBuilder.AddColumn<Guid>(
                name: "OfferId1",
                table: "Candidates",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Candidates_OfferId1",
                table: "Candidates",
                column: "OfferId1");

            migrationBuilder.AddForeignKey(
                name: "FK_Candidates_Offers_OfferId1",
                table: "Candidates",
                column: "OfferId1",
                principalTable: "Offers",
                principalColumn: "Id");
        }
    }
}
