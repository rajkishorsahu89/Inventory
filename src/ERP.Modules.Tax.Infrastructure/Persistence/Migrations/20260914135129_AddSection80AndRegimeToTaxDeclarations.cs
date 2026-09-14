using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Tax.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSection80AndRegimeToTaxDeclarations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // dotnet ef generated defaultValue: "" here, which is not a valid
            // TaxRegime enum member under HasConversion<string>() — the same bug
            // class caught in AddOffCyclePayrollRuns and AddFinancialYearAndRegime-
            // ToTaxSlabs. Any declaration submitted before this phase existed had no
            // regime concept, and Decision 9 already settled that the entity
            // defaults to Old — so backfilling "" rows to "Old" is the correct,
            // backward-compatible interpretation, not an arbitrary choice.
            migrationBuilder.AddColumn<string>(
                name: "Regime",
                schema: "tax",
                table: "EmployeeTaxDeclarations",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "Old");

            migrationBuilder.AddColumn<decimal>(
                name: "Section80CAmount",
                schema: "tax",
                table: "EmployeeTaxDeclarations",
                type: "decimal(12,2)",
                precision: 12,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "Section80DParents",
                schema: "tax",
                table: "EmployeeTaxDeclarations",
                type: "decimal(12,2)",
                precision: 12,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "Section80DSelfAndFamily",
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
                name: "Regime",
                schema: "tax",
                table: "EmployeeTaxDeclarations");

            migrationBuilder.DropColumn(
                name: "Section80CAmount",
                schema: "tax",
                table: "EmployeeTaxDeclarations");

            migrationBuilder.DropColumn(
                name: "Section80DParents",
                schema: "tax",
                table: "EmployeeTaxDeclarations");

            migrationBuilder.DropColumn(
                name: "Section80DSelfAndFamily",
                schema: "tax",
                table: "EmployeeTaxDeclarations");
        }
    }
}
