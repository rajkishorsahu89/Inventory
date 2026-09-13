using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Payroll.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AllowSalaryStructureRevisions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_SalaryStructures_TenantId_EmployeeId",
                schema: "payroll",
                table: "SalaryStructures");

            migrationBuilder.CreateIndex(
                name: "IX_SalaryStructures_TenantId_EmployeeId",
                schema: "payroll",
                table: "SalaryStructures",
                columns: new[] { "TenantId", "EmployeeId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_SalaryStructures_TenantId_EmployeeId",
                schema: "payroll",
                table: "SalaryStructures");

            migrationBuilder.CreateIndex(
                name: "IX_SalaryStructures_TenantId_EmployeeId",
                schema: "payroll",
                table: "SalaryStructures",
                columns: new[] { "TenantId", "EmployeeId" },
                unique: true);
        }
    }
}
