using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Maintenance.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddWorkOrderAsset : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "AssetId",
                schema: "maintenance",
                table: "WorkOrders",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AssetName",
                schema: "maintenance",
                table: "WorkOrders",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AssetId",
                schema: "maintenance",
                table: "WorkOrders");

            migrationBuilder.DropColumn(
                name: "AssetName",
                schema: "maintenance",
                table: "WorkOrders");
        }
    }
}
