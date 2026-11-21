using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Sales.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddSalesPersonCreditLimit : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "SalesPerson",
                schema: "sales",
                table: "SalesOrders",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SalesPerson",
                schema: "sales",
                table: "SalesQuotations",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "CreditLimit",
                schema: "sales",
                table: "Customers",
                type: "decimal(18,4)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SalesPerson",
                schema: "sales",
                table: "SalesOrders");

            migrationBuilder.DropColumn(
                name: "SalesPerson",
                schema: "sales",
                table: "SalesQuotations");

            migrationBuilder.DropColumn(
                name: "CreditLimit",
                schema: "sales",
                table: "Customers");
        }
    }
}
