using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Platform.Persistence.Migrations;

public partial class AddUserModuleAccess : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "UserModuleAccess",
            schema: "platform",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                OrganisationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                ModuleCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_UserModuleAccess", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_UserModuleAccess_UserId_OrganisationId_ModuleCode",
            schema: "platform",
            table: "UserModuleAccess",
            columns: new[] { "UserId", "OrganisationId", "ModuleCode" },
            unique: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "UserModuleAccess",
            schema: "platform");
    }
}
