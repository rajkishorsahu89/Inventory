using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Quality.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class QualityGapsClosure : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // AQL columns on Inspections
            migrationBuilder.AddColumn<Guid>(
                name: "AqlPlanId",
                schema: "quality",
                table: "Inspections",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AqlDecision",
                schema: "quality",
                table: "Inspections",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DefectsFound",
                schema: "quality",
                table: "Inspections",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "LotSize",
                schema: "quality",
                table: "Inspections",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SampleSize",
                schema: "quality",
                table: "Inspections",
                type: "int",
                nullable: true);

            // AqlSamplingPlans
            migrationBuilder.CreateTable(
                name: "AqlPlans",
                schema: "quality",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    AqlLevel = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AqlPlans", x => x.Id);
                });

            // AqlSamplingRows
            migrationBuilder.CreateTable(
                name: "AqlRows",
                schema: "quality",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PlanId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LotSizeMin = table.Column<int>(type: "int", nullable: false),
                    LotSizeMax = table.Column<int>(type: "int", nullable: false),
                    SampleSize = table.Column<int>(type: "int", nullable: false),
                    AcceptNumber = table.Column<int>(type: "int", nullable: false),
                    RejectNumber = table.Column<int>(type: "int", nullable: false),
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AqlRows", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AqlRows_AqlPlans_PlanId",
                        column: x => x.PlanId,
                        principalSchema: "quality",
                        principalTable: "AqlPlans",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AqlRows_PlanId",
                schema: "quality",
                table: "AqlRows",
                column: "PlanId");

            // InspectionTemplates
            migrationBuilder.CreateTable(
                name: "Templates",
                schema: "quality",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ProductId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ProductName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    SupplierId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SupplierName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Instructions = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Templates", x => x.Id);
                });

            // InspectionTemplateLines
            migrationBuilder.CreateTable(
                name: "TemplateLines",
                schema: "quality",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TemplateId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CheckPoint = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Criteria = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TemplateLines", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TemplateLines_Templates_TemplateId",
                        column: x => x.TemplateId,
                        principalSchema: "quality",
                        principalTable: "Templates",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TemplateLines_TemplateId",
                schema: "quality",
                table: "TemplateLines",
                column: "TemplateId");

            // NonConformanceReports
            migrationBuilder.CreateTable(
                name: "Ncrs",
                schema: "quality",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    NcrNumber = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Source = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    InspectionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ProductName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Disposition = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    AssignedTo = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    DueDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ClosingNotes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    ClosedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Ncrs", x => x.Id);
                });

            // QualityDocuments
            migrationBuilder.CreateTable(
                name: "Documents",
                schema: "quality",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DocNumber = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    DocType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Revision = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    EffectiveDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ReviewDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ApprovedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Content = table.Column<string>(type: "nvarchar(max)", maxLength: 10000, nullable: true),
                    FilePath = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Documents", x => x.Id);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "Documents", schema: "quality");
            migrationBuilder.DropTable(name: "Ncrs", schema: "quality");
            migrationBuilder.DropTable(name: "TemplateLines", schema: "quality");
            migrationBuilder.DropTable(name: "Templates", schema: "quality");
            migrationBuilder.DropTable(name: "AqlRows", schema: "quality");
            migrationBuilder.DropTable(name: "AqlPlans", schema: "quality");

            migrationBuilder.DropColumn(name: "AqlPlanId", schema: "quality", table: "Inspections");
            migrationBuilder.DropColumn(name: "AqlDecision", schema: "quality", table: "Inspections");
            migrationBuilder.DropColumn(name: "DefectsFound", schema: "quality", table: "Inspections");
            migrationBuilder.DropColumn(name: "LotSize", schema: "quality", table: "Inspections");
            migrationBuilder.DropColumn(name: "SampleSize", schema: "quality", table: "Inspections");
        }
    }
}
