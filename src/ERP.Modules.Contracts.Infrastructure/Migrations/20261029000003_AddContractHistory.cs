using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Contracts.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddContractHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "RenewedFromId",
                schema: "contracts",
                table: "Contracts",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ContractHistory",
                schema: "contracts",
                columns: table => new
                {
                    Id          = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId    = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ContractId  = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EventType   = table.Column<string>(type: "nvarchar(30)",  maxLength: 30,  nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Actor       = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    OccurredAt  = table.Column<DateTime>(type: "datetime2", nullable: false),
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ContractHistory", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ContractHistory_ContractId",
                schema: "contracts",
                table: "ContractHistory",
                column: "ContractId");

            migrationBuilder.CreateIndex(
                name: "IX_ContractHistory_TenantId_ContractId",
                schema: "contracts",
                table: "ContractHistory",
                columns: new[] { "TenantId", "ContractId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "ContractHistory", schema: "contracts");
            migrationBuilder.DropColumn(name: "RenewedFromId", schema: "contracts", table: "Contracts");
        }
    }
}
