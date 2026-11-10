using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Purchasing.Infrastructure.Migrations
{
    public partial class AddLandedCosts : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "LandedCosts",
                schema: "purchasing",
                columns: table => new
                {
                    Id = table.Column<Guid>(nullable: false),
                    TenantId = table.Column<Guid>(nullable: false),
                    PoId = table.Column<Guid>(nullable: false),
                    PoNumber = table.Column<string>(maxLength: 50, nullable: false),
                    CostType = table.Column<string>(maxLength: 50, nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                    AllocationMethod = table.Column<string>(maxLength: 20, nullable: false),
                    Notes = table.Column<string>(maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTime>(nullable: false),
                },
                constraints: table => table.PrimaryKey("PK_LandedCosts", x => x.Id));

            migrationBuilder.CreateIndex(
                name: "IX_LandedCosts_PoId",
                schema: "purchasing",
                table: "LandedCosts",
                column: "PoId");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "LandedCosts", schema: "purchasing");
        }
    }
}
