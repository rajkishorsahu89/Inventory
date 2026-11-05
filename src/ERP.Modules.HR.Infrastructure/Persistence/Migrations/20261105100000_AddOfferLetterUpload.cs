using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.HR.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddOfferLetterUpload : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "OfferLetterFileName",
                schema: "hr",
                table: "Offer",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "OfferLetterStorageKey",
                schema: "hr",
                table: "Offer",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "OfferLetterFileName",
                schema: "hr",
                table: "Offer");

            migrationBuilder.DropColumn(
                name: "OfferLetterStorageKey",
                schema: "hr",
                table: "Offer");
        }
    }
}
