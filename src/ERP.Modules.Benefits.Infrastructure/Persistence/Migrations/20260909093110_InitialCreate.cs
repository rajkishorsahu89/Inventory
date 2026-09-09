using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Benefits.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "benefits");

            migrationBuilder.CreateTable(
                name: "EmployeePfProfiles",
                schema: "benefits",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmployeeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Uan = table.Column<string>(type: "nvarchar(12)", maxLength: 12, nullable: false),
                    PfApplicable = table.Column<bool>(type: "bit", nullable: false),
                    PensionApplicable = table.Column<bool>(type: "bit", nullable: false),
                    VoluntaryPfPercentage = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    EffectiveFrom = table.Column<DateOnly>(type: "date", nullable: false),
                    EffectiveTo = table.Column<DateOnly>(type: "date", nullable: true),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EmployeePfProfiles", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_EmployeePfProfiles_TenantId_EmployeeId",
                schema: "benefits",
                table: "EmployeePfProfiles",
                columns: new[] { "TenantId", "EmployeeId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "EmployeePfProfiles",
                schema: "benefits");
        }
    }
}
