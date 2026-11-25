using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Crm.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSocialPageConnections20261127 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SocialPageConnections",
                schema: "crm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SocialNetwork = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    PageId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    PageName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    PageAccessToken = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    InstagramAccountId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ConnectedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SocialPageConnections", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SocialPageConnections_TenantId",
                schema: "crm",
                table: "SocialPageConnections",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_SocialPageConnections_TenantId_SocialNetwork_PageId",
                schema: "crm",
                table: "SocialPageConnections",
                columns: new[] { "TenantId", "SocialNetwork", "PageId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SocialPageConnections",
                schema: "crm");
        }
    }
}
