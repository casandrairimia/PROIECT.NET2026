using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CampusCanteen.Api.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSyntheticDemandObservations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                CREATE TABLE IF NOT EXISTS "SyntheticDemandObservations" (
                    "Scenario" TEXT NOT NULL,
                    "Date" TEXT NOT NULL,
                    "MenuItemId" TEXT NOT NULL,
                    "MenuItemName" TEXT NOT NULL,
                    "PortionsSold" INTEGER NOT NULL,
                    "Seed" INTEGER NOT NULL,
                    "GeneratedAtUtc" TEXT NOT NULL,
                    CONSTRAINT "PK_SyntheticDemandObservations"
                        PRIMARY KEY ("Scenario", "Date", "MenuItemId")
                );
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SyntheticDemandObservations");
        }
    }
}
