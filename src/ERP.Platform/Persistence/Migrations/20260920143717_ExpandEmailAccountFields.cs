using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Platform.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ExpandEmailAccountFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Domain",
                schema: "platform",
                table: "EmailAccounts",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "EnableIncoming",
                schema: "platform",
                table: "EmailAccounts",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "EnableOutgoing",
                schema: "platform",
                table: "EmailAccounts",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<string>(
                name: "Service",
                schema: "platform",
                table: "EmailAccounts",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Domain",
                schema: "platform",
                table: "EmailAccounts");

            migrationBuilder.DropColumn(
                name: "EnableIncoming",
                schema: "platform",
                table: "EmailAccounts");

            migrationBuilder.DropColumn(
                name: "EnableOutgoing",
                schema: "platform",
                table: "EmailAccounts");

            migrationBuilder.DropColumn(
                name: "Service",
                schema: "platform",
                table: "EmailAccounts");
        }
    }
}
