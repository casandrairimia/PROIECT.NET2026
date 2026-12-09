using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CampusCanteen.Api.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddStockWaitlist : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "StockWaitlist",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    StudentId = table.Column<Guid>(type: "TEXT", nullable: false),
                    DailyMenuEntryId = table.Column<Guid>(type: "TEXT", nullable: false),
                    MenuDate = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    EnrolledAt = table.Column<DateTimeOffset>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StockWaitlist", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_StockWaitlist_DailyMenuEntryId",
                table: "StockWaitlist",
                column: "DailyMenuEntryId");

            migrationBuilder.CreateIndex(
                name: "IX_StockWaitlist_StudentId_DailyMenuEntryId",
                table: "StockWaitlist",
                columns: new[] { "StudentId", "DailyMenuEntryId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "StockWaitlist");
        }
    }
}
