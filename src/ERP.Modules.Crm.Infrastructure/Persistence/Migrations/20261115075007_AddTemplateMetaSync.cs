using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Crm.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTemplateMetaSync : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "WabaId",
                table: "InboxChannelSettings",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MetaTemplateId",
                table: "WhatsAppMessageTemplates",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ButtonsJson",
                table: "WhatsAppMessageTemplates",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "LastSyncedAt",
                table: "WhatsAppMessageTemplates",
                type: "datetime2",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "WabaId", table: "InboxChannelSettings");
            migrationBuilder.DropColumn(name: "MetaTemplateId", table: "WhatsAppMessageTemplates");
            migrationBuilder.DropColumn(name: "ButtonsJson", table: "WhatsAppMessageTemplates");
            migrationBuilder.DropColumn(name: "LastSyncedAt", table: "WhatsAppMessageTemplates");
        }
    }
}
