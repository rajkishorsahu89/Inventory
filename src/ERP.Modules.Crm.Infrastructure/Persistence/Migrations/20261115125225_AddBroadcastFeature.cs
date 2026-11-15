using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Crm.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddBroadcastFeature : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Columns ButtonsJson/LastSyncedAt/MetaTemplateId, WabaId,
            // ListButtonText/ListSectionsJson and TriggerButtonPayload were
            // applied directly via sqlcmd in AddTemplateMetaSync and
            // AddInteractiveChatbotSupport — skip here to avoid duplicate-column errors.

            migrationBuilder.CreateTable(
                name: "BroadcastCampaigns",
                schema: "crm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Channel = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    TemplateId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TemplateName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    StartedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CompletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    TotalCount = table.Column<int>(type: "int", nullable: false),
                    SentCount = table.Column<int>(type: "int", nullable: false),
                    FailedCount = table.Column<int>(type: "int", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BroadcastCampaigns", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "BroadcastRecipients",
                schema: "crm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BroadcastId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Phone = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ContactName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ErrorMessage = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    SentAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BroadcastRecipients", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BroadcastRecipients_BroadcastCampaigns_BroadcastId",
                        column: x => x.BroadcastId,
                        principalSchema: "crm",
                        principalTable: "BroadcastCampaigns",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_WhatsAppMessageTemplates_TenantId_MetaTemplateId",
                schema: "crm",
                table: "WhatsAppMessageTemplates",
                columns: new[] { "TenantId", "MetaTemplateId" });

            migrationBuilder.CreateIndex(
                name: "IX_BroadcastCampaigns_TenantId",
                schema: "crm",
                table: "BroadcastCampaigns",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_BroadcastRecipients_BroadcastId",
                schema: "crm",
                table: "BroadcastRecipients",
                column: "BroadcastId");

            migrationBuilder.CreateIndex(
                name: "IX_BroadcastRecipients_TenantId",
                schema: "crm",
                table: "BroadcastRecipients",
                column: "TenantId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BroadcastRecipients",
                schema: "crm");

            migrationBuilder.DropTable(
                name: "BroadcastCampaigns",
                schema: "crm");

            migrationBuilder.DropIndex(
                name: "IX_WhatsAppMessageTemplates_TenantId_MetaTemplateId",
                schema: "crm",
                table: "WhatsAppMessageTemplates");
        }
    }
}
