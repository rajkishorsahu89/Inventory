using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Crm.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InboxPhase7 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "CsatScore",
                schema: "crm",
                table: "Conversations",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ConversationLabels",
                schema: "crm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Color = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ConversationLabels", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ConversationLabelAssignments",
                schema: "crm",
                columns: table => new
                {
                    ConversationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LabelsId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ConversationLabelAssignments", x => new { x.ConversationId, x.LabelsId });
                    table.ForeignKey(
                        name: "FK_ConversationLabelAssignments_ConversationLabels_LabelsId",
                        column: x => x.LabelsId,
                        principalSchema: "crm",
                        principalTable: "ConversationLabels",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ConversationLabelAssignments_Conversations_ConversationId",
                        column: x => x.ConversationId,
                        principalSchema: "crm",
                        principalTable: "Conversations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ConversationLabelAssignments_LabelsId",
                schema: "crm",
                table: "ConversationLabelAssignments",
                column: "LabelsId");

            migrationBuilder.CreateIndex(
                name: "IX_ConversationLabels_TenantId",
                schema: "crm",
                table: "ConversationLabels",
                column: "TenantId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ConversationLabelAssignments",
                schema: "crm");

            migrationBuilder.DropTable(
                name: "ConversationLabels",
                schema: "crm");

            migrationBuilder.DropColumn(
                name: "CsatScore",
                schema: "crm",
                table: "Conversations");
        }
    }
}
