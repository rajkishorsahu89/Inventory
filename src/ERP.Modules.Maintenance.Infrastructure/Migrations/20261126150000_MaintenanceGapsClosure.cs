using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Maintenance.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class MaintenanceGapsClosure : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // ── MaintenanceSchedule new columns ───────────────────────────────
            migrationBuilder.AddColumn<string>(
                name: "ScheduleType",
                schema: "maintenance",
                table: "Schedules",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Time");

            migrationBuilder.AddColumn<string>(
                name: "MeterUnit",
                schema: "maintenance",
                table: "Schedules",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "MeterThreshold",
                schema: "maintenance",
                table: "Schedules",
                type: "decimal(18,4)",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "CurrentMeterReading",
                schema: "maintenance",
                table: "Schedules",
                type: "decimal(18,4)",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "LastMeterReadingAt",
                schema: "maintenance",
                table: "Schedules",
                type: "datetime2",
                nullable: true);

            // ── MaintenanceWorkOrder new columns ──────────────────────────────
            migrationBuilder.AddColumn<int>(
                name: "SlaResponseHours",
                schema: "maintenance",
                table: "WorkOrders",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SlaResolutionHours",
                schema: "maintenance",
                table: "WorkOrders",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "OpenedAt",
                schema: "maintenance",
                table: "WorkOrders",
                type: "datetime2",
                nullable: false,
                defaultValueSql: "GETUTCDATE()");

            migrationBuilder.AddColumn<DateTime>(
                name: "RespondedAt",
                schema: "maintenance",
                table: "WorkOrders",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "ResponseBreached",
                schema: "maintenance",
                table: "WorkOrders",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "ResolutionBreached",
                schema: "maintenance",
                table: "WorkOrders",
                type: "bit",
                nullable: false,
                defaultValue: false);

            // ── ScheduleMeterLogs table ───────────────────────────────────────
            migrationBuilder.CreateTable(
                name: "ScheduleMeterLogs",
                schema: "maintenance",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ScheduleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ReadingValue = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                    ReadingDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ReadingBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    TriggeredWorkOrderId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                },
                constraints: table => table.PrimaryKey("PK_ScheduleMeterLogs", x => x.Id));

            // ── WorkOrderPartLines table ──────────────────────────────────────
            migrationBuilder.CreateTable(
                name: "WorkOrderPartLines",
                schema: "maintenance",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    WorkOrderId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProductId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ProductName = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    QtyRequired = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                    Unit = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false, defaultValue: "pcs"),
                    QtyIssued = table.Column<decimal>(type: "decimal(18,4)", nullable: false, defaultValue: 0m),
                    IssuedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                },
                constraints: table => table.PrimaryKey("PK_WorkOrderPartLines", x => x.Id));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "WorkOrderPartLines", schema: "maintenance");
            migrationBuilder.DropTable(name: "ScheduleMeterLogs", schema: "maintenance");

            migrationBuilder.DropColumn(name: "ScheduleType", schema: "maintenance", table: "Schedules");
            migrationBuilder.DropColumn(name: "MeterUnit", schema: "maintenance", table: "Schedules");
            migrationBuilder.DropColumn(name: "MeterThreshold", schema: "maintenance", table: "Schedules");
            migrationBuilder.DropColumn(name: "CurrentMeterReading", schema: "maintenance", table: "Schedules");
            migrationBuilder.DropColumn(name: "LastMeterReadingAt", schema: "maintenance", table: "Schedules");

            migrationBuilder.DropColumn(name: "SlaResponseHours", schema: "maintenance", table: "WorkOrders");
            migrationBuilder.DropColumn(name: "SlaResolutionHours", schema: "maintenance", table: "WorkOrders");
            migrationBuilder.DropColumn(name: "OpenedAt", schema: "maintenance", table: "WorkOrders");
            migrationBuilder.DropColumn(name: "RespondedAt", schema: "maintenance", table: "WorkOrders");
            migrationBuilder.DropColumn(name: "ResponseBreached", schema: "maintenance", table: "WorkOrders");
            migrationBuilder.DropColumn(name: "ResolutionBreached", schema: "maintenance", table: "WorkOrders");
        }
    }
}
