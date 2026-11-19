using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Inventory.Infrastructure.Migrations
{
    public partial class AddInventoryGaps : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // CostingMethod + IsKit on Products
            migrationBuilder.AddColumn<string>(
                name: "CostingMethod",
                schema: "inventory",
                table: "Products",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "Average");

            migrationBuilder.AddColumn<bool>(
                name: "IsKit",
                schema: "inventory",
                table: "Products",
                type: "bit",
                nullable: false,
                defaultValue: false);

            // BinLocations table
            migrationBuilder.CreateTable(
                name: "BinLocations",
                schema: "inventory",
                columns: table => new
                {
                    Id          = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId    = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    WarehouseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Code        = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Name        = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    IsActive    = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAt   = table.Column<DateTime>(type: "datetime2", nullable: false),
                },
                constraints: table => table.PrimaryKey("PK_BinLocations", x => x.Id));

            migrationBuilder.CreateIndex(
                name: "IX_BinLocations_TenantId_WarehouseId_Code",
                schema: "inventory",
                table: "BinLocations",
                columns: new[] { "TenantId", "WarehouseId", "Code" },
                unique: true);

            // ProductKitLines table
            migrationBuilder.CreateTable(
                name: "ProductKitLines",
                schema: "inventory",
                columns: table => new
                {
                    Id                   = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId             = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    KitProductId         = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ComponentProductId   = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ComponentProductName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ComponentSku         = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Qty                  = table.Column<int>(type: "int", nullable: false),
                },
                constraints: table => table.PrimaryKey("PK_ProductKitLines", x => x.Id));

            migrationBuilder.CreateIndex(
                name: "IX_ProductKitLines_KitProductId",
                schema: "inventory",
                table: "ProductKitLines",
                column: "KitProductId");

            migrationBuilder.CreateIndex(
                name: "IX_ProductKitLines_KitProductId_ComponentProductId",
                schema: "inventory",
                table: "ProductKitLines",
                columns: new[] { "KitProductId", "ComponentProductId" },
                unique: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "ProductKitLines", schema: "inventory");
            migrationBuilder.DropTable(name: "BinLocations", schema: "inventory");
            migrationBuilder.DropColumn(name: "IsKit", schema: "inventory", table: "Products");
            migrationBuilder.DropColumn(name: "CostingMethod", schema: "inventory", table: "Products");
        }
    }
}
