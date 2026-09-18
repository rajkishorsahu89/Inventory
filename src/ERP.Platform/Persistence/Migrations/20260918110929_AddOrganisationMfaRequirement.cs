using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Platform.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddOrganisationMfaRequirement : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "RequireMfaForAllUsers",
                schema: "platform",
                table: "Organisations",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "RequireMfaForAllUsers",
                schema: "platform",
                table: "Organisations");
        }
    }
}
