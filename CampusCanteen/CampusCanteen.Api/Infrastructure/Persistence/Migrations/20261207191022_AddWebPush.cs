using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CampusCanteen.Api.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261207191022_AddWebPush : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "PushDeliveries",
            columns: table => new
            {
                Id = table.Column<long>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                DeviceId = table.Column<Guid>(type: "TEXT", nullable: false),
                Tag = table.Column<string>(type: "TEXT", nullable: false),
                Body = table.Column<string>(type: "TEXT", nullable: false),
                DueAt = table.Column<long>(type: "INTEGER", nullable: false),
                ExpiresAt = table.Column<long>(type: "INTEGER", nullable: false),
                Attempts = table.Column<int>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_PushDeliveries", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "PushDevices",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                AccountId = table.Column<Guid>(type: "TEXT", nullable: false),
                KitchenStaff = table.Column<bool>(type: "INTEGER", nullable: false),
                Endpoint = table.Column<string>(type: "TEXT", nullable: false),
                P256dh = table.Column<string>(type: "TEXT", nullable: false),
                Auth = table.Column<string>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_PushDevices", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_PushDeliveries_DueAt_Id",
            table: "PushDeliveries",
            columns: new[] { "DueAt", "Id" });

        migrationBuilder.CreateIndex(
            name: "IX_PushDevices_AccountId",
            table: "PushDevices",
            column: "AccountId");

        migrationBuilder.CreateIndex(
            name: "IX_PushDevices_Endpoint",
            table: "PushDevices",
            column: "Endpoint",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "PushDeliveries");

        migrationBuilder.DropTable(
            name: "PushDevices");
    }
}
