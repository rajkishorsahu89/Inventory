using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Inventory.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddBatchDesignatedApprovers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "DesignatedApproversJson",
                schema: "inventory",
                table: "StockAdjustmentBatches",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DesignatedApproversJson",
                schema: "inventory",
                table: "StockAdjustmentBatches");
        }
    }
}
