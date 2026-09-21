using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Platform.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPlatformStaffMfa : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "MfaEnabled",
                schema: "platform",
                table: "PlatformStaffUsers",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "MfaSecret",
                schema: "platform",
                table: "PlatformStaffUsers",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "PlatformStaffMfaBackupCodes",
                schema: "platform",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StaffUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CodeHash = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Used = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UsedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PlatformStaffMfaBackupCodes", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PlatformStaffMfaBackupCodes_StaffUserId_Used",
                schema: "platform",
                table: "PlatformStaffMfaBackupCodes",
                columns: new[] { "StaffUserId", "Used" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PlatformStaffMfaBackupCodes",
                schema: "platform");

            migrationBuilder.DropColumn(
                name: "MfaEnabled",
                schema: "platform",
                table: "PlatformStaffUsers");

            migrationBuilder.DropColumn(
                name: "MfaSecret",
                schema: "platform",
                table: "PlatformStaffUsers");
        }
    }
}
