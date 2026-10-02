using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.HR.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSelfAssessment : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "SelfAssessedAt",
                schema: "hr",
                table: "PerformanceReview",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SelfComments",
                schema: "hr",
                table: "PerformanceReview",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SelfRating",
                schema: "hr",
                table: "PerformanceReview",
                type: "int",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SelfAssessedAt",
                schema: "hr",
                table: "PerformanceReview");

            migrationBuilder.DropColumn(
                name: "SelfComments",
                schema: "hr",
                table: "PerformanceReview");

            migrationBuilder.DropColumn(
                name: "SelfRating",
                schema: "hr",
                table: "PerformanceReview");
        }
    }
}
