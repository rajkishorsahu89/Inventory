using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Platform.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPlatformStaffRole : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Existing rows predate StaffRole entirely — default them to SuperAdmin
            // rather than an empty string, which HasConversion<string>() can't parse
            // back into the enum on the next read (every account created before this
            // migration was, in practice, being used as a full admin already).
            migrationBuilder.AddColumn<string>(
                name: "Role",
                schema: "platform",
                table: "PlatformStaffUsers",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "SuperAdmin");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Role",
                schema: "platform",
                table: "PlatformStaffUsers");
        }
    }
}
