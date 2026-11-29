using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Subscriptions.Infrastructure.Migrations;

public partial class AddSupportTickets : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "SupportTickets",
            schema: "subscriptions",
            columns: table => new
            {
                Id            = table.Column<Guid>(nullable: false),
                TenantId      = table.Column<Guid>(nullable: false),
                SubscriptionId = table.Column<Guid>(nullable: false),
                CustomerName  = table.Column<string>(maxLength: 300, nullable: false),
                CustomerEmail = table.Column<string>(maxLength: 300, nullable: false),
                Subject       = table.Column<string>(maxLength: 500, nullable: false),
                Description   = table.Column<string>(maxLength: 4000, nullable: false),
                Status        = table.Column<string>(maxLength: 20, nullable: false, defaultValue: "Open"),
                Priority      = table.Column<string>(maxLength: 20, nullable: false, defaultValue: "Medium"),
                Resolution    = table.Column<string>(maxLength: 2000, nullable: true),
                CreatedAt     = table.Column<DateTime>(nullable: false),
                UpdatedAt     = table.Column<DateTime>(nullable: false),
            },
            constraints: table => { table.PrimaryKey("PK_SupportTickets", x => x.Id); });

        migrationBuilder.CreateIndex(
            name: "IX_SupportTickets_SubscriptionId",
            schema: "subscriptions",
            table: "SupportTickets",
            column: "SubscriptionId");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "SupportTickets", schema: "subscriptions");
    }
}
