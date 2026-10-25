using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.HR.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddActivityMonitoring : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ActivityHeartbeats",
                schema: "hr",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmployeeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Timestamp = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    PageRoute = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ActivityHeartbeats", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "EmployeeActivitySummaries",
                schema: "hr",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmployeeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Date = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ActiveSeconds = table.Column<int>(type: "int", nullable: false),
                    IdleSeconds = table.Column<int>(type: "int", nullable: false),
                    LastSeenAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EmployeeActivitySummaries", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ActivityHeartbeats_TenantId_EmployeeId_Timestamp",
                schema: "hr",
                table: "ActivityHeartbeats",
                columns: new[] { "TenantId", "EmployeeId", "Timestamp" });

            migrationBuilder.CreateIndex(
                name: "IX_EmployeeActivitySummaries_TenantId_EmployeeId_Date",
                schema: "hr",
                table: "EmployeeActivitySummaries",
                columns: new[] { "TenantId", "EmployeeId", "Date" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "ActivityHeartbeats", schema: "hr");
            migrationBuilder.DropTable(name: "EmployeeActivitySummaries", schema: "hr");
        }
    }
}
