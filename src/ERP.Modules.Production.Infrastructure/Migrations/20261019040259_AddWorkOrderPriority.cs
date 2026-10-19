using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Production.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddWorkOrderPriority : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Priority",
                schema: "production",
                table: "WorkOrders",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Normal");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Priority",
                schema: "production",
                table: "WorkOrders");
        }
    }
}
