using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Crm.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAutomationMultiChannel : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Channel",
                schema: "crm",
                table: "BroadcastAutomations",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "WhatsApp");

            migrationBuilder.AddColumn<string>(
                name: "AgentScript",
                schema: "crm",
                table: "BroadcastAutomations",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Channel",
                schema: "crm",
                table: "BroadcastAutomations");

            migrationBuilder.DropColumn(
                name: "AgentScript",
                schema: "crm",
                table: "BroadcastAutomations");
        }
    }
}
