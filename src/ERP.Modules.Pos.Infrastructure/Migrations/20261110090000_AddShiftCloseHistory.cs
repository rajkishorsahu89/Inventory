using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Pos.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddShiftCloseHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ShiftCloseRecords",
                schema: "pos",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ShiftDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CountedCash = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                    RecordedCash = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                    Variance = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ClosedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ClosedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ShiftCloseRecords", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ShiftCloseDenominations",
                schema: "pos",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ShiftCloseRecordId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Value = table.Column<int>(type: "int", nullable: false),
                    Count = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ShiftCloseDenominations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ShiftCloseDenominations_ShiftCloseRecords_ShiftCloseRecordId",
                        column: x => x.ShiftCloseRecordId,
                        principalSchema: "pos",
                        principalTable: "ShiftCloseRecords",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ShiftCloseRecords_TenantId_ShiftDate",
                schema: "pos",
                table: "ShiftCloseRecords",
                columns: new[] { "TenantId", "ShiftDate" });

            migrationBuilder.CreateIndex(
                name: "IX_ShiftCloseDenominations_ShiftCloseRecordId",
                schema: "pos",
                table: "ShiftCloseDenominations",
                column: "ShiftCloseRecordId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "ShiftCloseDenominations", schema: "pos");
            migrationBuilder.DropTable(name: "ShiftCloseRecords", schema: "pos");
        }
    }
}
