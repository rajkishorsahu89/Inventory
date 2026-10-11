using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Platform.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddOrganisationAiEnabledModules : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AiEnabledModules",
                schema: "platform",
                table: "Organisations",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AiEnabledModules",
                schema: "platform",
                table: "Organisations");
        }
    }
}
