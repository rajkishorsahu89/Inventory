using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Tax.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddWindowSchedule : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "StartsAt",
                schema: "tax",
                table: "TaxDeclarationWindows",
                type: "datetime2",
                nullable: false,
                defaultValueSql: "GETUTCDATE()");

            migrationBuilder.AddColumn<DateTime>(
                name: "EndsAt",
                schema: "tax",
                table: "TaxDeclarationWindows",
                type: "datetime2",
                nullable: false,
                defaultValueSql: "DATEADD(day, 30, GETUTCDATE())");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "StartsAt",
                schema: "tax",
                table: "TaxDeclarationWindows");

            migrationBuilder.DropColumn(
                name: "EndsAt",
                schema: "tax",
                table: "TaxDeclarationWindows");
        }
    }
}
