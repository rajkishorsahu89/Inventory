using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Subscriptions.Infrastructure.Migrations;

public partial class AddTicketComments : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "TicketComments",
            schema: "subscriptions",
            columns: table => new
            {
                Id         = table.Column<Guid>(nullable: false),
                TenantId   = table.Column<Guid>(nullable: false),
                TicketId   = table.Column<Guid>(nullable: false),
                Body       = table.Column<string>(maxLength: 4000, nullable: false),
                AuthorName = table.Column<string>(maxLength: 300, nullable: false),
                AuthorType = table.Column<string>(maxLength: 20, nullable: false, defaultValue: "Staff"),
                CreatedAt  = table.Column<DateTime>(nullable: false),
            },
            constraints: table => { table.PrimaryKey("PK_TicketComments", x => x.Id); });

        migrationBuilder.CreateIndex(
            name: "IX_TicketComments_TicketId",
            schema: "subscriptions",
            table: "TicketComments",
            column: "TicketId");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "TicketComments", schema: "subscriptions");
    }
}
