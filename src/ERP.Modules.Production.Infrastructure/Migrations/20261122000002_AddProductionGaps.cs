using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Production.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddProductionGaps : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // New columns on WorkOrders
            migrationBuilder.AddColumn<bool>(
                name: "IsSubcontracted",
                schema: "production",
                table: "WorkOrders",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "SubcontractorName",
                schema: "production",
                table: "WorkOrders",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SubcontractPORef",
                schema: "production",
                table: "WorkOrders",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ProgressPct",
                schema: "production",
                table: "WorkOrders",
                type: "int",
                nullable: false,
                defaultValue: 0);

            // WorkCenters table
            migrationBuilder.CreateTable(
                name: "WorkCenters",
                schema: "production",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Capacity = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WorkCenters", x => x.Id);
                });

            // WorkOrderOperations table
            migrationBuilder.CreateTable(
                name: "WorkOrderOperations",
                schema: "production",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    WorkOrderId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    WorkCenterId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    WorkCenterName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    OperationName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    PlannedDurationHrs = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    ActualDurationHrs = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    Sequence = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false, defaultValue: "Pending"),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WorkOrderOperations", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_WorkOrderOperations_WorkOrderId",
                schema: "production",
                table: "WorkOrderOperations",
                column: "WorkOrderId");

            // WorkOrderScraps table
            migrationBuilder.CreateTable(
                name: "WorkOrderScraps",
                schema: "production",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    WorkOrderId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProductId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProductName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Qty = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    IsRework = table.Column<bool>(type: "bit", nullable: false),
                    RecordedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WorkOrderScraps", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_WorkOrderScraps_WorkOrderId",
                schema: "production",
                table: "WorkOrderScraps",
                column: "WorkOrderId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "WorkOrderScraps", schema: "production");
            migrationBuilder.DropTable(name: "WorkOrderOperations", schema: "production");
            migrationBuilder.DropTable(name: "WorkCenters", schema: "production");
            migrationBuilder.DropColumn(name: "IsSubcontracted", schema: "production", table: "WorkOrders");
            migrationBuilder.DropColumn(name: "SubcontractorName", schema: "production", table: "WorkOrders");
            migrationBuilder.DropColumn(name: "SubcontractPORef", schema: "production", table: "WorkOrders");
            migrationBuilder.DropColumn(name: "ProgressPct", schema: "production", table: "WorkOrders");
        }
    }
}
