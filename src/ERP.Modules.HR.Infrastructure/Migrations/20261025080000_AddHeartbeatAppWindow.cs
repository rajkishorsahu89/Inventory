using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.HR.Infrastructure.Migrations
{
    public partial class AddHeartbeatAppWindow : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AppName",
                schema: "hr",
                table: "ActivityHeartbeats",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "WindowTitle",
                schema: "hr",
                table: "ActivityHeartbeats",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "AppName", schema: "hr", table: "ActivityHeartbeats");
            migrationBuilder.DropColumn(name: "WindowTitle", schema: "hr", table: "ActivityHeartbeats");
        }
    }
}
