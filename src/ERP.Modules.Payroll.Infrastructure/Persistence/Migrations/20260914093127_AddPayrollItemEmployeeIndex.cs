using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Payroll.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPayrollItemEmployeeIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_PayrollItems_EmployeeId_PayrollRunId",
                schema: "payroll",
                table: "PayrollItems",
                columns: new[] { "EmployeeId", "PayrollRunId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_PayrollItems_EmployeeId_PayrollRunId",
                schema: "payroll",
                table: "PayrollItems");
        }
    }
}
