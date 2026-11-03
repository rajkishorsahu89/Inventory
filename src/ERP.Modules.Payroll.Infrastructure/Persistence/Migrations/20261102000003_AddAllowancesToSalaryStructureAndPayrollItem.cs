using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Payroll.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAllowancesToSalaryStructureAndPayrollItem : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // SalaryStructures — optional allowance columns, default 0
            migrationBuilder.AddColumn<decimal>(
                name: "LtaAllowance",
                schema: "payroll",
                table: "SalaryStructures",
                type: "decimal(12,2)",
                precision: 12,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "MobileAllowance",
                schema: "payroll",
                table: "SalaryStructures",
                type: "decimal(12,2)",
                precision: 12,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "PetrolAllowance",
                schema: "payroll",
                table: "SalaryStructures",
                type: "decimal(12,2)",
                precision: 12,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "DriverAllowance",
                schema: "payroll",
                table: "SalaryStructures",
                type: "decimal(12,2)",
                precision: 12,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "ProfessionalImprovementAllowance",
                schema: "payroll",
                table: "SalaryStructures",
                type: "decimal(12,2)",
                precision: 12,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "InternetAllowance",
                schema: "payroll",
                table: "SalaryStructures",
                type: "decimal(12,2)",
                precision: 12,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "MealAllowance",
                schema: "payroll",
                table: "SalaryStructures",
                type: "decimal(12,2)",
                precision: 12,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            // PayrollItems — snapshot of the above at run time
            migrationBuilder.AddColumn<decimal>(
                name: "LtaAllowance",
                schema: "payroll",
                table: "PayrollItems",
                type: "decimal(12,2)",
                precision: 12,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "MobileAllowance",
                schema: "payroll",
                table: "PayrollItems",
                type: "decimal(12,2)",
                precision: 12,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "PetrolAllowance",
                schema: "payroll",
                table: "PayrollItems",
                type: "decimal(12,2)",
                precision: 12,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "DriverAllowance",
                schema: "payroll",
                table: "PayrollItems",
                type: "decimal(12,2)",
                precision: 12,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "ProfessionalImprovementAllowance",
                schema: "payroll",
                table: "PayrollItems",
                type: "decimal(12,2)",
                precision: 12,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "InternetAllowance",
                schema: "payroll",
                table: "PayrollItems",
                type: "decimal(12,2)",
                precision: 12,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "MealAllowance",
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
            foreach (var col in new[] { "LtaAllowance", "MobileAllowance", "PetrolAllowance", "DriverAllowance",
                "ProfessionalImprovementAllowance", "InternetAllowance", "MealAllowance" })
            {
                migrationBuilder.DropColumn(name: col, schema: "payroll", table: "SalaryStructures");
                migrationBuilder.DropColumn(name: col, schema: "payroll", table: "PayrollItems");
            }
        }
    }
}
