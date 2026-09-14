using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Payroll.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPayrollRunReversal : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_PayrollRuns_TenantId_PayPeriodYear_PayPeriodMonth",
                schema: "payroll",
                table: "PayrollRuns");

            migrationBuilder.AddColumn<string>(
                name: "ReversalReason",
                schema: "payroll",
                table: "PayrollRuns",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ReversedAt",
                schema: "payroll",
                table: "PayrollRuns",
                type: "datetime2",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_PayrollRuns_TenantId_PayPeriodYear_PayPeriodMonth",
                schema: "payroll",
                table: "PayrollRuns",
                columns: new[] { "TenantId", "PayPeriodYear", "PayPeriodMonth" },
                unique: true,
                filter: "[Status] <> 'Reversed'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_PayrollRuns_TenantId_PayPeriodYear_PayPeriodMonth",
                schema: "payroll",
                table: "PayrollRuns");

            migrationBuilder.DropColumn(
                name: "ReversalReason",
                schema: "payroll",
                table: "PayrollRuns");

            migrationBuilder.DropColumn(
                name: "ReversedAt",
                schema: "payroll",
                table: "PayrollRuns");

            migrationBuilder.CreateIndex(
                name: "IX_PayrollRuns_TenantId_PayPeriodYear_PayPeriodMonth",
                schema: "payroll",
                table: "PayrollRuns",
                columns: new[] { "TenantId", "PayPeriodYear", "PayPeriodMonth" },
                unique: true);
        }
    }
}
