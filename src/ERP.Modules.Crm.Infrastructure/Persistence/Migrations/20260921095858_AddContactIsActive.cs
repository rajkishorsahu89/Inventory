using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Crm.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddContactIsActive : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Every pre-existing contact was, in effect, active (the concept simply
            // didn't exist before this column) — defaulting new/existing rows to
            // false would silently deactivate every contact already in the system.
            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                schema: "crm",
                table: "Contacts",
                type: "bit",
                nullable: false,
                defaultValue: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsActive",
                schema: "crm",
                table: "Contacts");
        }
    }
}
