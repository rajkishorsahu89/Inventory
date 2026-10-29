using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Contracts.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddContractPartySignatureAndSigningToken : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "PartySignatureData",
                schema: "contracts",
                table: "Contracts",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PartySignatureName",
                schema: "contracts",
                table: "Contracts",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PartySignatureType",
                schema: "contracts",
                table: "Contracts",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "PartySignedAt",
                schema: "contracts",
                table: "Contracts",
                type: "datetime2",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ContractSigningTokens",
                schema: "contracts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ContractId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Token = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    OrgName = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false, defaultValue: ""),
                    ExpiresAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UsedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ContractSigningTokens", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ContractSigningTokens_Contracts_ContractId",
                        column: x => x.ContractId,
                        principalSchema: "contracts",
                        principalTable: "Contracts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ContractSigningTokens_ContractId",
                schema: "contracts",
                table: "ContractSigningTokens",
                column: "ContractId");

            migrationBuilder.CreateIndex(
                name: "IX_ContractSigningTokens_Token",
                schema: "contracts",
                table: "ContractSigningTokens",
                column: "Token",
                unique: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "ContractSigningTokens", schema: "contracts");
            migrationBuilder.DropColumn(name: "PartySignatureData", schema: "contracts", table: "Contracts");
            migrationBuilder.DropColumn(name: "PartySignatureName", schema: "contracts", table: "Contracts");
            migrationBuilder.DropColumn(name: "PartySignatureType", schema: "contracts", table: "Contracts");
            migrationBuilder.DropColumn(name: "PartySignedAt", schema: "contracts", table: "Contracts");
        }
    }
}
