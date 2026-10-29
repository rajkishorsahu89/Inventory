using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Maintenance.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddSchedulePendingPoId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "PendingPoId",
                schema: "maintenance",
                table: "Schedules",
                type: "uniqueidentifier",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PendingPoId",
                schema: "maintenance",
                table: "Schedules");
        }
    }
}
