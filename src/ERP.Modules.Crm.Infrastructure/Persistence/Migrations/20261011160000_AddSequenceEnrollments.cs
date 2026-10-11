using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Crm.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSequenceEnrollments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SequenceEnrollments",
                schema: "crm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SequenceId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ContactType = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    ContactId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    CurrentStepIndex = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    EnrolledAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CompletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SequenceEnrollments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SequenceEnrollments_EmailSequences_SequenceId",
                        column: x => x.SequenceId,
                        principalSchema: "crm",
                        principalTable: "EmailSequences",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SequenceEnrollments_SequenceId",
                schema: "crm",
                table: "SequenceEnrollments",
                column: "SequenceId");

            migrationBuilder.CreateIndex(
                name: "IX_SequenceEnrollments_TenantId",
                schema: "crm",
                table: "SequenceEnrollments",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_SequenceEnrollments_ContactType_ContactId",
                schema: "crm",
                table: "SequenceEnrollments",
                columns: new[] { "ContactType", "ContactId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SequenceEnrollments",
                schema: "crm");
        }
    }
}
