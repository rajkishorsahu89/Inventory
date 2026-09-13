using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Benefits.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AllowPfReEnrollment : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_EmployeePfProfiles_TenantId_EmployeeId",
                schema: "benefits",
                table: "EmployeePfProfiles");

            migrationBuilder.CreateIndex(
                name: "IX_EmployeePfProfiles_TenantId_EmployeeId",
                schema: "benefits",
                table: "EmployeePfProfiles",
                columns: new[] { "TenantId", "EmployeeId" },
                unique: true,
                filter: "[EffectiveTo] IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_EmployeePfProfiles_TenantId_EmployeeId",
                schema: "benefits",
                table: "EmployeePfProfiles");

            migrationBuilder.CreateIndex(
                name: "IX_EmployeePfProfiles_TenantId_EmployeeId",
                schema: "benefits",
                table: "EmployeePfProfiles",
                columns: new[] { "TenantId", "EmployeeId" },
                unique: true);
        }
    }
}
