using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Crm.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddMarketingFeatures20261128 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Add RecurringType to existing BroadcastCampaigns
            migrationBuilder.AddColumn<string>(
                name: "RecurringType",
                schema: "crm",
                table: "BroadcastCampaigns",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "MarketingAbTests",
                schema: "crm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    SplitPercent = table.Column<int>(type: "int", nullable: false),
                    WinnerCriteria = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    StartedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    EndedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    WinnerId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MarketingAbTests", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "MarketingAbTestVariants",
                schema: "crm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AbTestId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Label = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    TemplateId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TemplateName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    SentCount = table.Column<int>(type: "int", nullable: false),
                    DeliveredCount = table.Column<int>(type: "int", nullable: false),
                    ClickCount = table.Column<int>(type: "int", nullable: false),
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MarketingAbTestVariants", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MarketingAbTestVariants_MarketingAbTests_AbTestId",
                        column: x => x.AbTestId,
                        principalSchema: "crm",
                        principalTable: "MarketingAbTests",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "MarketingTrackedLinks",
                schema: "crm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OriginalUrl = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    ShortCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    UtmSource = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    UtmMedium = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    UtmCampaign = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    UtmTerm = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    UtmContent = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ClickCount = table.Column<int>(type: "int", nullable: false),
                    UniqueClicks = table.Column<int>(type: "int", nullable: false),
                    LastClickAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MarketingTrackedLinks", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "MarketingCampaignRois",
                schema: "crm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CampaignId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RevenueGoal = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    ActualRevenue = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    Currency = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MarketingCampaignRois", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "MarketingContactImportBatches",
                schema: "crm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FileName = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    TotalRows = table.Column<int>(type: "int", nullable: false),
                    ImportedCount = table.Column<int>(type: "int", nullable: false),
                    FailedCount = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    TargetSegmentId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MarketingContactImportBatches", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "MarketingContactConsents",
                schema: "crm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ContactId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Phone = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ContactName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    WhatsApp = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Email = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Sms = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MarketingContactConsents", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "MarketingOptInForms",
                schema: "crm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    FieldsJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    TargetSegmentId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SubmissionsCount = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EmbedToken = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MarketingOptInForms", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "MarketingQrCodes",
                schema: "crm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    WhatsappNumber = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    PrefillText = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    TargetUrl = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    TargetSegmentId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ScansCount = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MarketingQrCodes", x => x.Id);
                });

            // Indexes
            migrationBuilder.CreateIndex(
                name: "IX_MarketingAbTests_TenantId",
                schema: "crm",
                table: "MarketingAbTests",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_MarketingAbTestVariants_TenantId",
                schema: "crm",
                table: "MarketingAbTestVariants",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_MarketingAbTestVariants_AbTestId",
                schema: "crm",
                table: "MarketingAbTestVariants",
                column: "AbTestId");

            migrationBuilder.CreateIndex(
                name: "IX_MarketingTrackedLinks_TenantId",
                schema: "crm",
                table: "MarketingTrackedLinks",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_MarketingCampaignRois_TenantId",
                schema: "crm",
                table: "MarketingCampaignRois",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_MarketingContactImportBatches_TenantId",
                schema: "crm",
                table: "MarketingContactImportBatches",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_MarketingContactConsents_TenantId",
                schema: "crm",
                table: "MarketingContactConsents",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_MarketingOptInForms_TenantId",
                schema: "crm",
                table: "MarketingOptInForms",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_MarketingQrCodes_TenantId",
                schema: "crm",
                table: "MarketingQrCodes",
                column: "TenantId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "MarketingAbTestVariants", schema: "crm");
            migrationBuilder.DropTable(name: "MarketingAbTests", schema: "crm");
            migrationBuilder.DropTable(name: "MarketingTrackedLinks", schema: "crm");
            migrationBuilder.DropTable(name: "MarketingCampaignRois", schema: "crm");
            migrationBuilder.DropTable(name: "MarketingContactImportBatches", schema: "crm");
            migrationBuilder.DropTable(name: "MarketingContactConsents", schema: "crm");
            migrationBuilder.DropTable(name: "MarketingOptInForms", schema: "crm");
            migrationBuilder.DropTable(name: "MarketingQrCodes", schema: "crm");

            migrationBuilder.DropColumn(
                name: "RecurringType",
                schema: "crm",
                table: "BroadcastCampaigns");
        }
    }
}
