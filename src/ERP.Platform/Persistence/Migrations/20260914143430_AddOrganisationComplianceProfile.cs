using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Platform.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddOrganisationComplianceProfile : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Pan",
                schema: "platform",
                table: "Organisations",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RegisteredAddress",
                schema: "platform",
                table: "Organisations",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Tan",
                schema: "platform",
                table: "Organisations",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Pan",
                schema: "platform",
                table: "Organisations");

            migrationBuilder.DropColumn(
                name: "RegisteredAddress",
                schema: "platform",
                table: "Organisations");

            migrationBuilder.DropColumn(
                name: "Tan",
                schema: "platform",
                table: "Organisations");
        }
    }
}
