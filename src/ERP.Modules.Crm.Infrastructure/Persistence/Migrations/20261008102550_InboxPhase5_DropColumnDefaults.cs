using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Crm.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InboxPhase5_DropColumnDefaults : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "Body",
                schema: "crm",
                table: "ConversationMessages",
                type: "nvarchar(4000)",
                maxLength: 4000,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(4000)",
                oldMaxLength: 4000);

            migrationBuilder.AddColumn<string>(
                name: "AttachmentType",
                schema: "crm",
                table: "ConversationMessages",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AttachmentUrl",
                schema: "crm",
                table: "ConversationMessages",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DeliveryStatus",
                schema: "crm",
                table: "ConversationMessages",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "ExternalMessageId",
                schema: "crm",
                table: "ConversationMessages",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsNote",
                schema: "crm",
                table: "ConversationMessages",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "WhatsAppMessageTemplates",
                schema: "crm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Language = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Category = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    BodyText = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WhatsAppMessageTemplates", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ConversationMessages_ExternalMessageId",
                schema: "crm",
                table: "ConversationMessages",
                column: "ExternalMessageId",
                filter: "[ExternalMessageId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_WhatsAppMessageTemplates_TenantId",
                schema: "crm",
                table: "WhatsAppMessageTemplates",
                column: "TenantId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "WhatsAppMessageTemplates",
                schema: "crm");

            migrationBuilder.DropIndex(
                name: "IX_ConversationMessages_ExternalMessageId",
                schema: "crm",
                table: "ConversationMessages");

            migrationBuilder.DropColumn(
                name: "AttachmentType",
                schema: "crm",
                table: "ConversationMessages");

            migrationBuilder.DropColumn(
                name: "AttachmentUrl",
                schema: "crm",
                table: "ConversationMessages");

            migrationBuilder.DropColumn(
                name: "DeliveryStatus",
                schema: "crm",
                table: "ConversationMessages");

            migrationBuilder.DropColumn(
                name: "ExternalMessageId",
                schema: "crm",
                table: "ConversationMessages");

            migrationBuilder.DropColumn(
                name: "IsNote",
                schema: "crm",
                table: "ConversationMessages");

            migrationBuilder.AlterColumn<string>(
                name: "Body",
                schema: "crm",
                table: "ConversationMessages",
                type: "nvarchar(4000)",
                maxLength: 4000,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(4000)",
                oldMaxLength: 4000,
                oldNullable: true);
        }
    }
}
