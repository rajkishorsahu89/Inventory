using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Contracts.Infrastructure.Migrations
{
    public partial class AddAmendmentsAndClauses : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Add missing approval signature columns (from approval workflow that didn't include them)
            migrationBuilder.AddColumn<string>(
                name: "SignatureType",
                schema: "contracts",
                table: "ContractApprovals",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SignatureName",
                schema: "contracts",
                table: "ContractApprovals",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SignatureData",
                schema: "contracts",
                table: "ContractApprovals",
                type: "text",
                nullable: true);

            // Contract amendments
            migrationBuilder.CreateTable(
                name: "ContractAmendments",
                schema: "contracts",
                columns: table => new
                {
                    Id            = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId      = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ContractId    = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VersionNumber = table.Column<int>(type: "int", nullable: false),
                    Description   = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    ChangeType    = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    AmendedBy     = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    AmendedAt     = table.Column<DateTime>(type: "datetime2", nullable: false),
                },
                constraints: table => table.PrimaryKey("PK_ContractAmendments", x => x.Id));

            migrationBuilder.CreateIndex(
                name: "IX_ContractAmendments_ContractId",
                schema: "contracts",
                table: "ContractAmendments",
                column: "ContractId");

            migrationBuilder.CreateIndex(
                name: "IX_ContractAmendments_TenantId_ContractId",
                schema: "contracts",
                table: "ContractAmendments",
                columns: new[] { "TenantId", "ContractId" });

            // Clause library
            migrationBuilder.CreateTable(
                name: "ContractClauses",
                schema: "contracts",
                columns: table => new
                {
                    Id        = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId  = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Title     = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Content   = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Category  = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                },
                constraints: table => table.PrimaryKey("PK_ContractClauses", x => x.Id));

            migrationBuilder.CreateIndex(
                name: "IX_ContractClauses_TenantId",
                schema: "contracts",
                table: "ContractClauses",
                column: "TenantId");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "ContractAmendments", schema: "contracts");
            migrationBuilder.DropTable(name: "ContractClauses", schema: "contracts");
            migrationBuilder.DropColumn(name: "SignatureType", schema: "contracts", table: "ContractApprovals");
            migrationBuilder.DropColumn(name: "SignatureName", schema: "contracts", table: "ContractApprovals");
            migrationBuilder.DropColumn(name: "SignatureData", schema: "contracts", table: "ContractApprovals");
        }
    }
}
