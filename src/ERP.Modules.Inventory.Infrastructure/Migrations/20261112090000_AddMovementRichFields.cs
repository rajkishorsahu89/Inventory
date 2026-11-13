using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Inventory.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddMovementRichFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "BalanceAfter",
                schema: "inventory",
                table: "StockMovements",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "Reference",
                schema: "inventory",
                table: "StockMovements",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Warehouse",
                schema: "inventory",
                table: "StockMovements",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CreatedBy",
                schema: "inventory",
                table: "StockMovements",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "BalanceAfter", schema: "inventory", table: "StockMovements");
            migrationBuilder.DropColumn(name: "Reference",    schema: "inventory", table: "StockMovements");
            migrationBuilder.DropColumn(name: "Warehouse",    schema: "inventory", table: "StockMovements");
            migrationBuilder.DropColumn(name: "CreatedBy",    schema: "inventory", table: "StockMovements");
        }
    }
}
