using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Pos.Infrastructure.Migrations
{
    public partial class AddSplitPaymentDiscountRulesSettings : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PosSalePayments",
                schema: "pos",
                columns: table => new
                {
                    Id       = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SaleId   = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Method   = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Amount   = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                },
                constraints: table => table.PrimaryKey("PK_PosSalePayments", x => x.Id));

            migrationBuilder.CreateIndex(
                name: "IX_PosSalePayments_SaleId",
                schema: "pos",
                table: "PosSalePayments",
                column: "SaleId");

            migrationBuilder.CreateIndex(
                name: "IX_PosSalePayments_TenantId_SaleId",
                schema: "pos",
                table: "PosSalePayments",
                columns: new[] { "TenantId", "SaleId" });

            migrationBuilder.CreateTable(
                name: "PosDiscountRules",
                schema: "pos",
                columns: table => new
                {
                    Id           = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId     = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Category     = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    DiscountPct  = table.Column<decimal>(type: "decimal(5,2)", nullable: false),
                    MinCartValue = table.Column<decimal>(type: "decimal(18,4)", nullable: true),
                    ValidFrom    = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ValidTo      = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IsActive     = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAt    = table.Column<DateTime>(type: "datetime2", nullable: false),
                },
                constraints: table => table.PrimaryKey("PK_PosDiscountRules", x => x.Id));

            migrationBuilder.CreateIndex(
                name: "IX_PosDiscountRules_TenantId_IsActive",
                schema: "pos",
                table: "PosDiscountRules",
                columns: new[] { "TenantId", "IsActive" });

            migrationBuilder.CreateTable(
                name: "PosHardwareSettings",
                schema: "pos",
                columns: table => new
                {
                    Id                       = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId                 = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CashDrawerWebhookUrl     = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ReceiptPrinterWebhookUrl = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    PrintReceiptOnSale       = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                },
                constraints: table => table.PrimaryKey("PK_PosHardwareSettings", x => x.Id));

            migrationBuilder.CreateIndex(
                name: "IX_PosHardwareSettings_TenantId",
                schema: "pos",
                table: "PosHardwareSettings",
                column: "TenantId",
                unique: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "PosSalePayments", schema: "pos");
            migrationBuilder.DropTable(name: "PosDiscountRules", schema: "pos");
            migrationBuilder.DropTable(name: "PosHardwareSettings", schema: "pos");
        }
    }
}
