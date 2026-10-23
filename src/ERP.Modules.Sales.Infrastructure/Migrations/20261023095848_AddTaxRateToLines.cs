using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Sales.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddTaxRateToLines : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_TicketComments_SupportTickets_TicketId",
                schema: "sales",
                table: "TicketComments");

            migrationBuilder.AddColumn<decimal>(
                name: "TaxRatePercent",
                schema: "sales",
                table: "SalesQuotationLines",
                type: "decimal(5,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "TaxRatePercent",
                schema: "sales",
                table: "SalesOrderLines",
                type: "decimal(5,2)",
                nullable: false,
                defaultValue: 0m);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "TaxRatePercent",
                schema: "sales",
                table: "SalesQuotationLines");

            migrationBuilder.DropColumn(
                name: "TaxRatePercent",
                schema: "sales",
                table: "SalesOrderLines");

            migrationBuilder.AddForeignKey(
                name: "FK_TicketComments_SupportTickets_TicketId",
                schema: "sales",
                table: "TicketComments",
                column: "TicketId",
                principalSchema: "sales",
                principalTable: "SupportTickets",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
