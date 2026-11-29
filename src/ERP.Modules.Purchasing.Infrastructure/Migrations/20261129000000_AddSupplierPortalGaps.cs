using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Purchasing.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddSupplierPortalGaps : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Add ResponseNotes column to PurchaseRfqs for supplier quote responses
            migrationBuilder.AddColumn<string>(
                name: "ResponseNotes",
                schema: "purchasing",
                table: "PurchaseRfqs",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            // Create SupplierDocuments table for quality certs, test reports, etc.
            migrationBuilder.CreateTable(
                name: "SupplierDocuments",
                schema: "purchasing",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SupplierId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PoId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DocumentType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    FileName = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    StorageKey = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    UploadedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SupplierDocuments", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SupplierDocuments_SupplierId",
                schema: "purchasing",
                table: "SupplierDocuments",
                column: "SupplierId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SupplierDocuments",
                schema: "purchasing");

            migrationBuilder.DropColumn(
                name: "ResponseNotes",
                schema: "purchasing",
                table: "PurchaseRfqs");
        }
    }
}
