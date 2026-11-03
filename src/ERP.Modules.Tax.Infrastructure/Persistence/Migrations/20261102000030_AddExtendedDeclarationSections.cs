using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Tax.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddExtendedDeclarationSections : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "HomeLoanInterestAmount",
                schema: "tax",
                table: "EmployeeTaxDeclarations",
                type: "decimal(12,2)",
                precision: 12,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "NpsContributionAmount",
                schema: "tax",
                table: "EmployeeTaxDeclarations",
                type: "decimal(12,2)",
                precision: 12,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "EducationLoanInterestAmount",
                schema: "tax",
                table: "EmployeeTaxDeclarations",
                type: "decimal(12,2)",
                precision: 12,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "Donation80GAmount",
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
            migrationBuilder.DropColumn(name: "HomeLoanInterestAmount", schema: "tax", table: "EmployeeTaxDeclarations");
            migrationBuilder.DropColumn(name: "NpsContributionAmount", schema: "tax", table: "EmployeeTaxDeclarations");
            migrationBuilder.DropColumn(name: "EducationLoanInterestAmount", schema: "tax", table: "EmployeeTaxDeclarations");
            migrationBuilder.DropColumn(name: "Donation80GAmount", schema: "tax", table: "EmployeeTaxDeclarations");
        }
    }
}
