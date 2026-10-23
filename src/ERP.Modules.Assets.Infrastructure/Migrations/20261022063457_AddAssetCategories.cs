using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Assets.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddAssetCategories : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AssetDepreciations_Assets_AssetId",
                schema: "assets",
                table: "AssetDepreciations");

            migrationBuilder.CreateTable(
                name: "AssetCategories",
                schema: "assets",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AssetCategories", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AssetCategories_TenantId_Name",
                schema: "assets",
                table: "AssetCategories",
                columns: new[] { "TenantId", "Name" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AssetCategories",
                schema: "assets");

            migrationBuilder.AddForeignKey(
                name: "FK_AssetDepreciations_Assets_AssetId",
                schema: "assets",
                table: "AssetDepreciations",
                column: "AssetId",
                principalSchema: "assets",
                principalTable: "Assets",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
