using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Assets.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddDisposalAndAlertColumns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "DisposalProceeds",
                schema: "assets",
                table: "Assets",
                type: "decimal(18,4)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DisposalReason",
                schema: "assets",
                table: "Assets",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "DisposedAt",
                schema: "assets",
                table: "Assets",
                type: "datetime2",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DisposalProceeds",
                schema: "assets",
                table: "Assets");

            migrationBuilder.DropColumn(
                name: "DisposalReason",
                schema: "assets",
                table: "Assets");

            migrationBuilder.DropColumn(
                name: "DisposedAt",
                schema: "assets",
                table: "Assets");
        }
    }
}
