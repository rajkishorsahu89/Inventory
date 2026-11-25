using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Crm.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTemplateChannel20261126 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Channel",
                schema: "crm",
                table: "WhatsAppMessageTemplates",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "WhatsApp");

            migrationBuilder.CreateIndex(
                name: "IX_WhatsAppMessageTemplates_TenantId_Channel",
                schema: "crm",
                table: "WhatsAppMessageTemplates",
                columns: new[] { "TenantId", "Channel" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_WhatsAppMessageTemplates_TenantId_Channel",
                schema: "crm",
                table: "WhatsAppMessageTemplates");

            migrationBuilder.DropColumn(
                name: "Channel",
                schema: "crm",
                table: "WhatsAppMessageTemplates");
        }
    }
}
