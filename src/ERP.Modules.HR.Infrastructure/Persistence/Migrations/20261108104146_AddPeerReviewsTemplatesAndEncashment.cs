using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.HR.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPeerReviewsTemplatesAndEncashment : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "LeaveEncashmentRequest",
                schema: "hr",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmployeeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LeaveType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Days = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    RequestedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ProcessedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LeaveEncashmentRequest", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PeerReview",
                schema: "hr",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ParentReviewId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PeerEmployeeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Rating = table.Column<int>(type: "int", nullable: true),
                    Comments = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    NominatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    SubmittedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PeerReview", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ReviewTemplate",
                schema: "hr",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    QuestionsJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReviewTemplate", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_LeaveEncashmentRequest_EmployeeId",
                schema: "hr",
                table: "LeaveEncashmentRequest",
                column: "EmployeeId");

            migrationBuilder.CreateIndex(
                name: "IX_PeerReview_ParentReviewId",
                schema: "hr",
                table: "PeerReview",
                column: "ParentReviewId");

            migrationBuilder.CreateIndex(
                name: "IX_PeerReview_PeerEmployeeId",
                schema: "hr",
                table: "PeerReview",
                column: "PeerEmployeeId");

            migrationBuilder.CreateIndex(
                name: "IX_ReviewTemplate_TenantId_Name",
                schema: "hr",
                table: "ReviewTemplate",
                columns: new[] { "TenantId", "Name" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "LeaveEncashmentRequest",
                schema: "hr");

            migrationBuilder.DropTable(
                name: "PeerReview",
                schema: "hr");

            migrationBuilder.DropTable(
                name: "ReviewTemplate",
                schema: "hr");
        }
    }
}
