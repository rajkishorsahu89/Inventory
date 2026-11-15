using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Crm.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddInteractiveChatbotSupport : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "TriggerButtonPayload",
                table: "AutomationFlows",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ListButtonText",
                table: "AutomationSteps",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ListSectionsJson",
                table: "AutomationSteps",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "TriggerButtonPayload", table: "AutomationFlows");
            migrationBuilder.DropColumn(name: "ListButtonText", table: "AutomationSteps");
            migrationBuilder.DropColumn(name: "ListSectionsJson", table: "AutomationSteps");
        }
    }
}
