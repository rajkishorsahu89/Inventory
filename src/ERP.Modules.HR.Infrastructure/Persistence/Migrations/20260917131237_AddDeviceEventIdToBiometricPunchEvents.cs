using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.HR.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddDeviceEventIdToBiometricPunchEvents : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "DeviceEventId",
                schema: "attendance",
                table: "BiometricPunchEvents",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_BiometricPunchEvents_TenantId_DeviceId_DeviceEventId",
                schema: "attendance",
                table: "BiometricPunchEvents",
                columns: new[] { "TenantId", "DeviceId", "DeviceEventId" },
                unique: true,
                filter: "[DeviceEventId] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_BiometricPunchEvents_TenantId_DeviceId_DeviceEventId",
                schema: "attendance",
                table: "BiometricPunchEvents");

            migrationBuilder.DropColumn(
                name: "DeviceEventId",
                schema: "attendance",
                table: "BiometricPunchEvents");
        }
    }
}
