using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Contracts.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddContractAttachmentPdf : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "HasCustomPdf",
                schema: "contracts",
                table: "Contracts",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "HasCustomPdf",
                schema: "contracts",
                table: "Contracts");
        }
    }
}
