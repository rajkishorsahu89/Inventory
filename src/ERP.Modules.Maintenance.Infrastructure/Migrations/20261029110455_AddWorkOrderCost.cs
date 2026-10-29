using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Maintenance.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddWorkOrderCost : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "ActualCost",
                schema: "maintenance",
                table: "WorkOrders",
                type: "decimal(18,2)",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "EstimatedCost",
                schema: "maintenance",
                table: "WorkOrders",
                type: "decimal(18,2)",
                nullable: false,
                defaultValue: 0m);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ActualCost",
                schema: "maintenance",
                table: "WorkOrders");

            migrationBuilder.DropColumn(
                name: "EstimatedCost",
                schema: "maintenance",
                table: "WorkOrders");
        }
    }
}
