using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Reports.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddReportEnhancements : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Parameters",
                schema: "reports",
                table: "ScheduledReports",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DeliveryChannel",
                schema: "reports",
                table: "ScheduledReports",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Email");

            migrationBuilder.CreateTable(
                name: "ScheduledReportRuns",
                schema: "reports",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ReportId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RanAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ErrorMessage = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    RecipientCount = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ScheduledReportRuns", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ScheduledReportRuns_ScheduledReports_ReportId",
                        column: x => x.ReportId,
                        principalSchema: "reports",
                        principalTable: "ScheduledReports",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ScheduledReportRuns_ReportId",
                schema: "reports",
                table: "ScheduledReportRuns",
                column: "ReportId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ScheduledReportRuns",
                schema: "reports");

            migrationBuilder.DropColumn(
                name: "Parameters",
                schema: "reports",
                table: "ScheduledReports");

            migrationBuilder.DropColumn(
                name: "DeliveryChannel",
                schema: "reports",
                table: "ScheduledReports");
        }
    }
}
