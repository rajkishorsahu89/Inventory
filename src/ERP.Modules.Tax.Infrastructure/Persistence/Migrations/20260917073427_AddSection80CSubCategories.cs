using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Tax.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSection80CSubCategories : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // The old flat total is renamed straight into OtherSection80CAmount
            // (not dropped) — we don't know its historical PPF/ELSS/etc. breakdown,
            // so "Other" is the honest bucket for whatever was already declared,
            // preserving any existing declaration's total rather than resetting it
            // to zero.
            migrationBuilder.RenameColumn(
                name: "Section80CAmount",
                schema: "tax",
                table: "EmployeeTaxDeclarations",
                newName: "OtherSection80CAmount");

            migrationBuilder.AddColumn<decimal>(
                name: "ElssAmount",
                schema: "tax",
                table: "EmployeeTaxDeclarations",
                type: "decimal(12,2)",
                precision: 12,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "HomeLoanPrincipalAmount",
                schema: "tax",
                table: "EmployeeTaxDeclarations",
                type: "decimal(12,2)",
                precision: 12,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "LifeInsurancePremiumAmount",
                schema: "tax",
                table: "EmployeeTaxDeclarations",
                type: "decimal(12,2)",
                precision: 12,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "TuitionFeesAmount",
                schema: "tax",
                table: "EmployeeTaxDeclarations",
                type: "decimal(12,2)",
                precision: 12,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "PpfAmount",
                schema: "tax",
                table: "EmployeeTaxDeclarations",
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
                name: "ElssAmount",
                schema: "tax",
                table: "EmployeeTaxDeclarations");

            migrationBuilder.DropColumn(
                name: "HomeLoanPrincipalAmount",
                schema: "tax",
                table: "EmployeeTaxDeclarations");

            migrationBuilder.DropColumn(
                name: "LifeInsurancePremiumAmount",
                schema: "tax",
                table: "EmployeeTaxDeclarations");

            migrationBuilder.DropColumn(
                name: "TuitionFeesAmount",
                schema: "tax",
                table: "EmployeeTaxDeclarations");

            migrationBuilder.DropColumn(
                name: "PpfAmount",
                schema: "tax",
                table: "EmployeeTaxDeclarations");

            migrationBuilder.RenameColumn(
                name: "OtherSection80CAmount",
                schema: "tax",
                table: "EmployeeTaxDeclarations",
                newName: "Section80CAmount");
        }
    }
}
