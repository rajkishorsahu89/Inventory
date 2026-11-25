using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Crm.Infrastructure.Persistence.Migrations;

public partial class AddDeliveryTrackingAndAutomations : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // ── BroadcastRecipient: add MetaMessageId, DeliveredAt, ReadAt, IsOptedOut ──
        migrationBuilder.AddColumn<string>(
            name: "MetaMessageId",
            schema: "crm",
            table: "BroadcastRecipients",
            type: "nvarchar(200)",
            maxLength: 200,
            nullable: true);

        migrationBuilder.AddColumn<DateTime>(
            name: "DeliveredAt",
            schema: "crm",
            table: "BroadcastRecipients",
            type: "datetime2",
            nullable: true);

        migrationBuilder.AddColumn<DateTime>(
            name: "ReadAt",
            schema: "crm",
            table: "BroadcastRecipients",
            type: "datetime2",
            nullable: true);

        migrationBuilder.AddColumn<bool>(
            name: "IsOptedOut",
            schema: "crm",
            table: "BroadcastRecipients",
            type: "bit",
            nullable: false,
            defaultValue: false);

        // Index for fast MetaMessageId lookup from webhook
        migrationBuilder.CreateIndex(
            name: "IX_BroadcastRecipients_MetaMessageId",
            schema: "crm",
            table: "BroadcastRecipients",
            column: "MetaMessageId");

        // ── BroadcastCampaign: add DeliveredCount, ReadCount ──
        migrationBuilder.AddColumn<int>(
            name: "DeliveredCount",
            schema: "crm",
            table: "BroadcastCampaigns",
            type: "int",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<int>(
            name: "ReadCount",
            schema: "crm",
            table: "BroadcastCampaigns",
            type: "int",
            nullable: false,
            defaultValue: 0);

        // ── BroadcastAutomations table ──
        migrationBuilder.CreateTable(
            name: "BroadcastAutomations",
            schema: "crm",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                TriggerEvent = table.Column<int>(type: "int", nullable: false),
                TemplateId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                TemplateName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                IsActive = table.Column<bool>(type: "bit", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                TotalFired = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                LastFiredAt = table.Column<DateTime>(type: "datetime2", nullable: true),
            },
            constraints: table => { table.PrimaryKey("PK_BroadcastAutomations", x => x.Id); });

        migrationBuilder.CreateIndex(
            name: "IX_BroadcastAutomations_TenantId",
            schema: "crm",
            table: "BroadcastAutomations",
            column: "TenantId");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "BroadcastAutomations", schema: "crm");
        migrationBuilder.DropIndex(name: "IX_BroadcastRecipients_MetaMessageId", schema: "crm", table: "BroadcastRecipients");
        migrationBuilder.DropColumn(name: "MetaMessageId", schema: "crm", table: "BroadcastRecipients");
        migrationBuilder.DropColumn(name: "DeliveredAt", schema: "crm", table: "BroadcastRecipients");
        migrationBuilder.DropColumn(name: "ReadAt", schema: "crm", table: "BroadcastRecipients");
        migrationBuilder.DropColumn(name: "IsOptedOut", schema: "crm", table: "BroadcastRecipients");
        migrationBuilder.DropColumn(name: "DeliveredCount", schema: "crm", table: "BroadcastCampaigns");
        migrationBuilder.DropColumn(name: "ReadCount", schema: "crm", table: "BroadcastCampaigns");
    }
}
