using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Payroll.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddOffCyclePayrollRuns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_PayrollRuns_TenantId_PayPeriodYear_PayPeriodMonth",
                schema: "payroll",
                table: "PayrollRuns");

            migrationBuilder.AddColumn<string>(
                name: "Reason",
                schema: "payroll",
                table: "PayrollRuns",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            // Existing rows need a real enum member, not EF's default "" for a
            // string column — "" would both fail HasConversion<string> deserialization
            // back into PayrollRunType and silently fall outside the filtered index's
            // "[RunType] = 'Regular'" predicate, breaking the uniqueness guarantee for
            // every pre-existing run.
            migrationBuilder.AddColumn<string>(
                name: "RunType",
                schema: "payroll",
                table: "PayrollRuns",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Regular");

            migrationBuilder.CreateIndex(
                name: "IX_PayrollRuns_TenantId_PayPeriodYear_PayPeriodMonth",
                schema: "payroll",
                table: "PayrollRuns",
                columns: new[] { "TenantId", "PayPeriodYear", "PayPeriodMonth" },
                unique: true,
                filter: "[Status] <> 'Reversed' AND [Status] <> 'Discarded' AND [RunType] = 'Regular'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_PayrollRuns_TenantId_PayPeriodYear_PayPeriodMonth",
                schema: "payroll",
                table: "PayrollRuns");

            migrationBuilder.DropColumn(
                name: "Reason",
                schema: "payroll",
                table: "PayrollRuns");

            migrationBuilder.DropColumn(
                name: "RunType",
                schema: "payroll",
                table: "PayrollRuns");

            migrationBuilder.CreateIndex(
                name: "IX_PayrollRuns_TenantId_PayPeriodYear_PayPeriodMonth",
                schema: "payroll",
                table: "PayrollRuns",
                columns: new[] { "TenantId", "PayPeriodYear", "PayPeriodMonth" },
                unique: true,
                filter: "[Status] <> 'Reversed' AND [Status] <> 'Discarded'");
        }
    }
}
