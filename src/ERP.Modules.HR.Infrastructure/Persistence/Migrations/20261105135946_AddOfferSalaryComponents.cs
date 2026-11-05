using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.HR.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddOfferSalaryComponents : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "BasicMonthly",
                schema: "hr",
                table: "Offer",
                type: "decimal(18,2)",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "DriverMonthly",
                schema: "hr",
                table: "Offer",
                type: "decimal(18,2)",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "HraMonthly",
                schema: "hr",
                table: "Offer",
                type: "decimal(18,2)",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "InternetMonthly",
                schema: "hr",
                table: "Offer",
                type: "decimal(18,2)",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "LtaMonthly",
                schema: "hr",
                table: "Offer",
                type: "decimal(18,2)",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "MobileMonthly",
                schema: "hr",
                table: "Offer",
                type: "decimal(18,2)",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "PetrolMonthly",
                schema: "hr",
                table: "Offer",
                type: "decimal(18,2)",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "ProfessionalImprovementMonthly",
                schema: "hr",
                table: "Offer",
                type: "decimal(18,2)",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "SpecialAllowanceMonthly",
                schema: "hr",
                table: "Offer",
                type: "decimal(18,2)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "BasicMonthly",
                schema: "hr",
                table: "Offer");

            migrationBuilder.DropColumn(
                name: "DriverMonthly",
                schema: "hr",
                table: "Offer");

            migrationBuilder.DropColumn(
                name: "HraMonthly",
                schema: "hr",
                table: "Offer");

            migrationBuilder.DropColumn(
                name: "InternetMonthly",
                schema: "hr",
                table: "Offer");

            migrationBuilder.DropColumn(
                name: "LtaMonthly",
                schema: "hr",
                table: "Offer");

            migrationBuilder.DropColumn(
                name: "MobileMonthly",
                schema: "hr",
                table: "Offer");

            migrationBuilder.DropColumn(
                name: "PetrolMonthly",
                schema: "hr",
                table: "Offer");

            migrationBuilder.DropColumn(
                name: "ProfessionalImprovementMonthly",
                schema: "hr",
                table: "Offer");

            migrationBuilder.DropColumn(
                name: "SpecialAllowanceMonthly",
                schema: "hr",
                table: "Offer");
        }
    }
}
