using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.HR.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddEmployeeCode : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "EmployeeCode",
                schema: "hr",
                table: "Employees",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            // Backfill any employees that already exist before the unique index below
            // is created — the column default above ("") would otherwise collide the
            // moment a tenant has more than one existing employee. Numbered per
            // tenant, oldest hire first, matching the ordering CreateEmployeeCommandHandler's
            // COUNT-based generator would have assigned them in if this column had
            // existed from day one.
            migrationBuilder.Sql(@"
                ;WITH Numbered AS (
                    SELECT Id, ROW_NUMBER() OVER (PARTITION BY TenantId ORDER BY DateOfJoining, Id) AS Rn
                    FROM hr.Employees
                )
                UPDATE e
                SET e.EmployeeCode = 'EMP-' + RIGHT('0000' + CAST(n.Rn AS varchar(10)), 4)
                FROM hr.Employees e
                JOIN Numbered n ON n.Id = e.Id;
            ");

            migrationBuilder.CreateIndex(
                name: "IX_Employees_TenantId_EmployeeCode",
                schema: "hr",
                table: "Employees",
                columns: new[] { "TenantId", "EmployeeCode" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Employees_TenantId_EmployeeCode",
                schema: "hr",
                table: "Employees");

            migrationBuilder.DropColumn(
                name: "EmployeeCode",
                schema: "hr",
                table: "Employees");
        }
    }
}
