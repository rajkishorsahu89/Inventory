using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Tax.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddFinancialYearAndRegimeToTaxSlabs : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_TaxSlabs_TenantId_MinIncome",
                schema: "tax",
                table: "TaxSlabs");

            // Existing rows were interpreted as MONTHLY boundaries (0-25k, 25k-50k,
            // 50k+) by the old flat placeholder engine. TaxCalculationService now
            // walks ANNUAL slab boundaries (see its own comments for why). A naive
            // generated default here (FinancialYearStartYear=0, Regime="") would both
            // (a) not be a valid TaxRegime enum member under HasConversion<string>(),
            // breaking deserialization of every existing row, exactly like the
            // AddOffCyclePayrollRuns migration's defaultValue:"" bug, and (b) leave
            // existing rows' Min/MaxIncome at their old monthly scale, so re-read as
            // annual boundaries they'd tax almost everyone at the top slab's rate
            // from rupee one. So: add the columns with a valid-but-temporary default,
            // then explicitly backfill FinancialYearStartYear from the migration's own
            // run date (not a hardcoded literal, so this migration behaves correctly
            // however late it's actually applied) and annualize the existing
            // Min/MaxIncome values in the same Up().
            migrationBuilder.AddColumn<int>(
                name: "FinancialYearStartYear",
                schema: "tax",
                table: "TaxSlabs",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "Regime",
                schema: "tax",
                table: "TaxSlabs",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "Old");

            migrationBuilder.Sql(@"
                DECLARE @CurrentMonth INT = MONTH(GETUTCDATE());
                DECLARE @CurrentYear INT = YEAR(GETUTCDATE());
                DECLARE @FinancialYearStartYear INT = CASE WHEN @CurrentMonth >= 4 THEN @CurrentYear ELSE @CurrentYear - 1 END;

                UPDATE [tax].[TaxSlabs]
                SET [FinancialYearStartYear] = @FinancialYearStartYear,
                    [MinIncome] = [MinIncome] * 12,
                    [MaxIncome] = [MaxIncome] * 12;
            ");

            migrationBuilder.CreateIndex(
                name: "IX_TaxSlabs_TenantId_FinancialYearStartYear_Regime_MinIncome",
                schema: "tax",
                table: "TaxSlabs",
                columns: new[] { "TenantId", "FinancialYearStartYear", "Regime", "MinIncome" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_TaxSlabs_TenantId_FinancialYearStartYear_Regime_MinIncome",
                schema: "tax",
                table: "TaxSlabs");

            migrationBuilder.DropColumn(
                name: "FinancialYearStartYear",
                schema: "tax",
                table: "TaxSlabs");

            migrationBuilder.DropColumn(
                name: "Regime",
                schema: "tax",
                table: "TaxSlabs");

            migrationBuilder.CreateIndex(
                name: "IX_TaxSlabs_TenantId_MinIncome",
                schema: "tax",
                table: "TaxSlabs",
                columns: new[] { "TenantId", "MinIncome" });
        }
    }
}
