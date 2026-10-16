using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Finance.Infrastructure.Migrations
{
    [DbContext(typeof(ERP.Modules.Finance.Infrastructure.Persistence.FinanceDbContext))]
    [Migration("20261015130000_AddGstReturns")]
    public partial class AddGstReturns : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "GstReturns",
                schema: "finance",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ReturnNumber = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Year = table.Column<int>(type: "int", nullable: false),
                    Month = table.Column<int>(type: "int", nullable: false),
                    OutputTax = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                    InputTax = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                    NetTax = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    FiledAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table => { table.PrimaryKey("PK_GstReturns", x => x.Id); });

            migrationBuilder.CreateIndex(
                name: "IX_GstReturns_TenantId",
                schema: "finance",
                table: "GstReturns",
                column: "TenantId");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "GstReturns", schema: "finance");
        }
    }
}
