using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Workflows.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddWorkflowInstanceEntityRef : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "EntityRef",
                schema: "workflows",
                table: "Instances",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "EntityRef",
                schema: "workflows",
                table: "Instances");
        }
    }
}
