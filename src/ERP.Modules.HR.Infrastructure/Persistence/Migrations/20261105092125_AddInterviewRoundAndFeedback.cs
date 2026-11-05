using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.HR.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddInterviewRoundAndFeedback : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "CommunicationRating",
                schema: "hr",
                table: "Interview",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CultureFitRating",
                schema: "hr",
                table: "Interview",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ProblemSolvingRating",
                schema: "hr",
                table: "Interview",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RoundLabel",
                schema: "hr",
                table: "Interview",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TechnicalRating",
                schema: "hr",
                table: "Interview",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "CandidateDocumentRequest",
                schema: "hr",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CandidateId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    RequestedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    StorageKey = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    OriginalFileName = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    UploadedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CandidateDocumentRequest", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CandidateDocumentRequest_CandidateId",
                schema: "hr",
                table: "CandidateDocumentRequest",
                column: "CandidateId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CandidateDocumentRequest",
                schema: "hr");

            migrationBuilder.DropColumn(
                name: "CommunicationRating",
                schema: "hr",
                table: "Interview");

            migrationBuilder.DropColumn(
                name: "CultureFitRating",
                schema: "hr",
                table: "Interview");

            migrationBuilder.DropColumn(
                name: "ProblemSolvingRating",
                schema: "hr",
                table: "Interview");

            migrationBuilder.DropColumn(
                name: "RoundLabel",
                schema: "hr",
                table: "Interview");

            migrationBuilder.DropColumn(
                name: "TechnicalRating",
                schema: "hr",
                table: "Interview");
        }
    }
}
