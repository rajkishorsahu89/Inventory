using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Sales.Infrastructure.Migrations
{
    public partial class AddInvoiceReminderTracking : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "LastOverdueReminderSentAt",
                schema: "sales",
                table: "CustomerInvoices",
                type: "datetime2",
                nullable: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "LastOverdueReminderSentAt",
                schema: "sales",
                table: "CustomerInvoices");
        }
    }
}
