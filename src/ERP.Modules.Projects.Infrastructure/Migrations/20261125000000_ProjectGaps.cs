using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Projects.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class ProjectGaps : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // ── Task dependency ────────────────────────────────────────────────
            migrationBuilder.AddColumn<Guid>(
                name: "DependsOnTaskId",
                schema: "projects",
                table: "ProjectTasks",
                type: "uniqueidentifier",
                nullable: true);

            // ── Project integration links ──────────────────────────────────────
            migrationBuilder.AddColumn<Guid>(
                name: "ContractId",
                schema: "projects",
                table: "Projects",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SalesOrderId",
                schema: "projects",
                table: "Projects",
                type: "uniqueidentifier",
                nullable: true);

            // ── ProjectExpenses ────────────────────────────────────────────────
            migrationBuilder.CreateTable(
                name: "ProjectExpenses",
                schema: "projects",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProjectId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Category = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Date = table.Column<DateOnly>(type: "date", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                },
                constraints: table => table.PrimaryKey("PK_ProjectExpenses", x => x.Id));

            migrationBuilder.CreateIndex(
                name: "IX_ProjectExpenses_ProjectId",
                schema: "projects",
                table: "ProjectExpenses",
                column: "ProjectId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectExpenses_TenantId",
                schema: "projects",
                table: "ProjectExpenses",
                column: "TenantId");

            // ── TaskAttachments ────────────────────────────────────────────────
            migrationBuilder.CreateTable(
                name: "TaskAttachments",
                schema: "projects",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TaskId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProjectId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FileName = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    StorageKey = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    ContentType = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    FileSizeBytes = table.Column<long>(type: "bigint", nullable: false),
                    UploadedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    UploadedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                },
                constraints: table => table.PrimaryKey("PK_TaskAttachments", x => x.Id));

            migrationBuilder.CreateIndex(
                name: "IX_TaskAttachments_TaskId",
                schema: "projects",
                table: "TaskAttachments",
                column: "TaskId");

            migrationBuilder.CreateIndex(
                name: "IX_TaskAttachments_ProjectId",
                schema: "projects",
                table: "TaskAttachments",
                column: "ProjectId");

            migrationBuilder.CreateIndex(
                name: "IX_TaskAttachments_TenantId",
                schema: "projects",
                table: "TaskAttachments",
                column: "TenantId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "TaskAttachments", schema: "projects");
            migrationBuilder.DropTable(name: "ProjectExpenses", schema: "projects");

            migrationBuilder.DropColumn(name: "DependsOnTaskId", schema: "projects", table: "ProjectTasks");
            migrationBuilder.DropColumn(name: "ContractId", schema: "projects", table: "Projects");
            migrationBuilder.DropColumn(name: "SalesOrderId", schema: "projects", table: "Projects");
        }
    }
}
