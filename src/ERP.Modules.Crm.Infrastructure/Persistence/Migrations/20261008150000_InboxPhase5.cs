using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Crm.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InboxPhase5 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // 1. IsNote column
            migrationBuilder.AddColumn<bool>(
                name: "IsNote",
                schema: "crm",
                table: "ConversationMessages",
                type: "bit",
                nullable: false,
                defaultValue: false);

            // 2. DeliveryStatus column
            migrationBuilder.AddColumn<string>(
                name: "DeliveryStatus",
                schema: "crm",
                table: "ConversationMessages",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "Sent");

            // 3. ExternalMessageId column + index
            migrationBuilder.AddColumn<string>(
                name: "ExternalMessageId",
                schema: "crm",
                table: "ConversationMessages",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ConversationMessages_ExternalMessageId",
                schema: "crm",
                table: "ConversationMessages",
                column: "ExternalMessageId",
                filter: "[ExternalMessageId] IS NOT NULL");

            // 4. WhatsAppMessageTemplates table
            migrationBuilder.CreateTable(
                name: "WhatsAppMessageTemplates",
                schema: "crm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Language = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Category = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    BodyText = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WhatsAppMessageTemplates", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_WhatsAppMessageTemplates_TenantId",
                schema: "crm",
                table: "WhatsAppMessageTemplates",
                column: "TenantId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "WhatsAppMessageTemplates", schema: "crm");
            migrationBuilder.DropIndex(name: "IX_ConversationMessages_ExternalMessageId", schema: "crm", table: "ConversationMessages");
            migrationBuilder.DropColumn(name: "ExternalMessageId", schema: "crm", table: "ConversationMessages");
            migrationBuilder.DropColumn(name: "DeliveryStatus", schema: "crm", table: "ConversationMessages");
            migrationBuilder.DropColumn(name: "IsNote", schema: "crm", table: "ConversationMessages");
        }
    }
}
