using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Purchasing.Infrastructure.Migrations
{
    [Microsoft.EntityFrameworkCore.Migrations.Migration("20261015150000_AddPoNumberToSupplierInvoices")]
    public partial class AddPoNumberToSupplierInvoices : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "PoNumber",
                schema: "purchasing",
                table: "SupplierInvoices",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PoNumber",
                schema: "purchasing",
                table: "SupplierInvoices");
        }
    }
}
