using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Pos.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddPointsUsedToSale : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "PointsUsed",
                schema: "pos",
                table: "Sales",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PointsUsed",
                schema: "pos",
                table: "Sales");
        }
    }
}
