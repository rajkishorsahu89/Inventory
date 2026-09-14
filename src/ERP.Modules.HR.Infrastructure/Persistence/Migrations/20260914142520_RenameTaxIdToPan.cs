using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.HR.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RenameTaxIdToPan : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // dotnet ef scaffolded this as DropColumn + AddColumn, which would
            // silently discard every existing employee's TaxId value — the same
            // "read every generated migration before applying" discipline that
            // caught the enum defaultValue bugs in prior phases, this time catching
            // outright data loss instead. Confirmed via sqlcmd that existing TaxId
            // values (only 1 row, max length 10) all fit the narrower Pan column, so
            // a true rename + a safe shrink is used instead.
            migrationBuilder.RenameColumn(
                name: "TaxId",
                schema: "hr",
                table: "Employees",
                newName: "Pan");

            migrationBuilder.AlterColumn<string>(
                name: "Pan",
                schema: "hr",
                table: "Employees",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100,
                oldNullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "Pan",
                schema: "hr",
                table: "Employees",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(10)",
                oldMaxLength: 10,
                oldNullable: true);

            migrationBuilder.RenameColumn(
                name: "Pan",
                schema: "hr",
                table: "Employees",
                newName: "TaxId");
        }
    }
}
