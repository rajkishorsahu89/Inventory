using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Payroll.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddEsiToPayrollItems : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "EsiEmployeeDeduction",
                schema: "payroll",
                table: "PayrollItems",
                type: "decimal(12,2)",
                precision: 12,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "EsiEmployerContribution",
                schema: "payroll",
                table: "PayrollItems",
                type: "decimal(12,2)",
                precision: 12,
                scale: 2,
                nullable: false,
                defaultValue: 0m);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "EsiEmployeeDeduction",
                schema: "payroll",
                table: "PayrollItems");

            migrationBuilder.DropColumn(
                name: "EsiEmployerContribution",
                schema: "payroll",
                table: "PayrollItems");
        }
    }
}
