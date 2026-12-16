using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CampusCanteen.Api.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261216091317_AddOrderPickupCode : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "PickupCode",
            table: "Orders",
            type: "TEXT",
            maxLength: 9,
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "IX_Orders_PickupCode",
            table: "Orders",
            column: "PickupCode",
            unique: true,
            filter: "\"PickupCode\" IS NOT NULL");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_Orders_PickupCode",
            table: "Orders");

        migrationBuilder.DropColumn(
            name: "PickupCode",
            table: "Orders");
    }
}
