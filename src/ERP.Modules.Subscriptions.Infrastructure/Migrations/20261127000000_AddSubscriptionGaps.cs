using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Subscriptions.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddSubscriptionGaps : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // ── Subscription: upgrade/downgrade + self-service portal ──────────
            migrationBuilder.AddColumn<Guid>(
                name: "PreviousPlanId",
                schema: "subscriptions",
                table: "Subscriptions",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PreviousPlanName",
                schema: "subscriptions",
                table: "Subscriptions",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "PlanChangedAt",
                schema: "subscriptions",
                table: "Subscriptions",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SelfServiceToken",
                schema: "subscriptions",
                table: "Subscriptions",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Subscriptions_TenantId_SelfServiceToken",
                schema: "subscriptions",
                table: "Subscriptions",
                columns: new[] { "TenantId", "SelfServiceToken" },
                unique: true,
                filter: "[SelfServiceToken] IS NOT NULL");

            // ── Payment: dunning + gateway ────────────────────────────────────
            migrationBuilder.AddColumn<int>(
                name: "FailedAttempts",
                schema: "subscriptions",
                table: "Payments",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTime>(
                name: "NextRetryAt",
                schema: "subscriptions",
                table: "Payments",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DunningStatus",
                schema: "subscriptions",
                table: "Payments",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "GatewayPaymentId",
                schema: "subscriptions",
                table: "Payments",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "GatewayProvider",
                schema: "subscriptions",
                table: "Payments",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            // ── DunningLogs ───────────────────────────────────────────────────
            migrationBuilder.CreateTable(
                name: "DunningLogs",
                schema: "subscriptions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PaymentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AttemptNumber = table.Column<int>(type: "int", nullable: false),
                    AttemptedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ErrorMessage = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    GatewayProvider = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DunningLogs", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_DunningLogs_PaymentId",
                schema: "subscriptions",
                table: "DunningLogs",
                column: "PaymentId");

            // ── RevenueEntries ────────────────────────────────────────────────
            migrationBuilder.CreateTable(
                name: "RevenueEntries",
                schema: "subscriptions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SubscriptionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PeriodStart = table.Column<DateTime>(type: "datetime2", nullable: false),
                    PeriodEnd = table.Column<DateTime>(type: "datetime2", nullable: false),
                    TotalAmount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    RecognizedAmount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    DeferredAmount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    RecognizedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    PostedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RevenueEntries", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RevenueEntries_SubscriptionId",
                schema: "subscriptions",
                table: "RevenueEntries",
                column: "SubscriptionId");

            migrationBuilder.CreateIndex(
                name: "IX_RevenueEntries_TenantId_SubscriptionId_PeriodStart",
                schema: "subscriptions",
                table: "RevenueEntries",
                columns: new[] { "TenantId", "SubscriptionId", "PeriodStart" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "DunningLogs", schema: "subscriptions");
            migrationBuilder.DropTable(name: "RevenueEntries", schema: "subscriptions");

            migrationBuilder.DropIndex(
                name: "IX_Subscriptions_TenantId_SelfServiceToken",
                schema: "subscriptions",
                table: "Subscriptions");

            migrationBuilder.DropColumn(name: "PreviousPlanId", schema: "subscriptions", table: "Subscriptions");
            migrationBuilder.DropColumn(name: "PreviousPlanName", schema: "subscriptions", table: "Subscriptions");
            migrationBuilder.DropColumn(name: "PlanChangedAt", schema: "subscriptions", table: "Subscriptions");
            migrationBuilder.DropColumn(name: "SelfServiceToken", schema: "subscriptions", table: "Subscriptions");
            migrationBuilder.DropColumn(name: "FailedAttempts", schema: "subscriptions", table: "Payments");
            migrationBuilder.DropColumn(name: "NextRetryAt", schema: "subscriptions", table: "Payments");
            migrationBuilder.DropColumn(name: "DunningStatus", schema: "subscriptions", table: "Payments");
            migrationBuilder.DropColumn(name: "GatewayPaymentId", schema: "subscriptions", table: "Payments");
            migrationBuilder.DropColumn(name: "GatewayProvider", schema: "subscriptions", table: "Payments");
        }
    }
}
