using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CampusCanteen.Api.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261209182118_AddOrderIdempotencyKeys : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "OrderIdempotencyKeys",
            columns: table => new
            {
                StudentId = table.Column<Guid>(type: "TEXT", nullable: false),
                Key = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                RequestHash = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                OrderId = table.Column<Guid>(type: "TEXT", nullable: false),
                CreatedAt = table.Column<string>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_OrderIdempotencyKeys", x => new { x.StudentId, x.Key });
                table.ForeignKey(
                    name: "FK_OrderIdempotencyKeys_Orders_OrderId",
                    column: x => x.OrderId,
                    principalTable: "Orders",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_OrderIdempotencyKeys_OrderId",
            table: "OrderIdempotencyKeys",
            column: "OrderId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "OrderIdempotencyKeys");
    }
}
