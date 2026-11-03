using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CampusCanteen.Api.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddOrderPersistence : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Orders",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    StudentId = table.Column<Guid>(type: "TEXT", nullable: false),
                    DailyMenuId = table.Column<Guid>(type: "TEXT", nullable: false),
                    MenuDate = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    PlacedAt = table.Column<string>(type: "TEXT", nullable: false),
                    CancellationDeadline = table.Column<DateTimeOffset>(type: "TEXT", nullable: false),
                    PickupWindowId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Status = table.Column<int>(type: "INTEGER", nullable: false),
                    TotalPrice = table.Column<decimal>(type: "TEXT", nullable: false),
                    Version = table.Column<long>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Orders", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Orders_DailyMenus_DailyMenuId",
                        column: x => x.DailyMenuId,
                        principalTable: "DailyMenus",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Orders_PickupWindows_PickupWindowId",
                        column: x => x.PickupWindowId,
                        principalTable: "PickupWindows",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "OrderLines",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    DailyMenuEntryId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Quantity = table.Column<int>(type: "INTEGER", nullable: false),
                    UnitPrice = table.Column<decimal>(type: "TEXT", nullable: false),
                    Subtotal = table.Column<decimal>(type: "TEXT", nullable: false),
                    OrderId = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrderLines", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OrderLines_DailyMenuEntries_DailyMenuEntryId",
                        column: x => x.DailyMenuEntryId,
                        principalTable: "DailyMenuEntries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OrderLines_Orders_OrderId",
                        column: x => x.OrderId,
                        principalTable: "Orders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_OrderLines_DailyMenuEntryId",
                table: "OrderLines",
                column: "DailyMenuEntryId");

            migrationBuilder.CreateIndex(
                name: "IX_OrderLines_OrderId_DailyMenuEntryId",
                table: "OrderLines",
                columns: new[] { "OrderId", "DailyMenuEntryId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Orders_DailyMenuId",
                table: "Orders",
                column: "DailyMenuId");

            migrationBuilder.CreateIndex(
                name: "IX_Orders_PickupWindowId",
                table: "Orders",
                column: "PickupWindowId");

            migrationBuilder.CreateIndex(
                name: "IX_Orders_StudentId_Status",
                table: "Orders",
                columns: new[] { "StudentId", "Status" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "OrderLines");

            migrationBuilder.DropTable(
                name: "Orders");
        }
    }
}
