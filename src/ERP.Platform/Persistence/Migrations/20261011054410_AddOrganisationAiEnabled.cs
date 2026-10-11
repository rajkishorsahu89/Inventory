using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Platform.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddOrganisationAiEnabled : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "AiEnabled",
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
                name: "AiEnabled",
                schema: "platform",
                table: "Organisations");
        }
    }
}
