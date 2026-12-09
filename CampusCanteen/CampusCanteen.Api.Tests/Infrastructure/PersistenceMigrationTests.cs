using CampusCanteen.Api.Infrastructure.Persistence;
using FluentAssertions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CampusCanteen.Api.Tests.Infrastructure;

public sealed class PersistenceMigrationTests
{
    [Fact]
    public async Task Given_LegacyDatabase_When_Initializing_Then_AddsOrderAndProfileTablesAndPreservesMenus()
    {
        var menuId = Guid.NewGuid();
        var entryId = Guid.NewGuid();
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await CreateLegacySchemaAsync(connection, menuId, entryId);

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSqlitePersistence(options => options.UseSqlite(connection));
        await using var provider = services.BuildServiceProvider();

        await provider.InitializeDatabaseAsync();
        await provider.InitializeDatabaseAsync();

        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CampusCanteenDbContext>();
        var menu = await db.DailyMenus.Include(value => value.Entries).SingleAsync();
        var tables = await db.Database
            .SqlQuery<string>($"SELECT name AS Value FROM sqlite_master WHERE type = 'table'")
            .ToListAsync();
        var appliedMigrations = await db.Database.GetAppliedMigrationsAsync();

        menu.Id.Should().Be(menuId);
        menu.Entries.Should().ContainSingle(entry =>
            entry.Id == entryId && entry.AvailableStock == 4 && entry.InitialStock == 7);
        tables.Should().Contain(new[]
        {
            "Orders", "OrderLines", "StudentProfiles", "SyntheticDemandObservations",
            "OrderNotifications", "EmailDeliveries"
        });
        tables.Should().NotContain("PushDevices");
        tables.Should().NotContain("PushDeliveries");
        appliedMigrations.Should().Equal(db.Database.GetMigrations());
        db.Database.HasPendingModelChanges().Should().BeFalse();
    }

    private static async Task CreateLegacySchemaAsync(
        SqliteConnection connection,
        Guid menuId,
        Guid entryId)
    {
        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            CREATE TABLE "DailyMenus" (
                "Id" TEXT NOT NULL CONSTRAINT "PK_DailyMenus" PRIMARY KEY,
                "Date" TEXT NOT NULL,
                "IsPublished" INTEGER NOT NULL,
                "OrderCutoff" TEXT NOT NULL
            );
            CREATE TABLE "DailyMenuEntries" (
                "Id" TEXT NOT NULL CONSTRAINT "PK_DailyMenuEntries" PRIMARY KEY,
                "MenuItemId" TEXT NOT NULL,
                "InitialStock" INTEGER NOT NULL,
                "AvailableStock" INTEGER NOT NULL,
                "Version" INTEGER NOT NULL,
                "DailyMenuId" TEXT NOT NULL,
                CONSTRAINT "FK_DailyMenuEntries_DailyMenus_DailyMenuId"
                    FOREIGN KEY ("DailyMenuId") REFERENCES "DailyMenus" ("Id") ON DELETE CASCADE
            );
            CREATE TABLE "PickupWindows" (
                "Id" TEXT NOT NULL CONSTRAINT "PK_PickupWindows" PRIMARY KEY,
                "StartsAt" TEXT NOT NULL,
                "EndsAt" TEXT NOT NULL,
                "Capacity" INTEGER NOT NULL,
                "BookedCount" INTEGER NOT NULL,
                "Version" INTEGER NOT NULL,
                "StartsAtUtcTicks" INTEGER NOT NULL
            );
            CREATE TABLE "MenuItems" (
                "Id" TEXT NOT NULL CONSTRAINT "PK_MenuItems" PRIMARY KEY,
                "Title" TEXT NOT NULL,
                "Description" TEXT NOT NULL,
                "Price" TEXT NOT NULL,
                "Ingredients" TEXT NOT NULL,
                "Allergens" TEXT NOT NULL
            );
            CREATE TABLE "__EFMigrationsHistory" (
                "MigrationId" TEXT NOT NULL CONSTRAINT "PK___EFMigrationsHistory" PRIMARY KEY,
                "ProductVersion" TEXT NOT NULL
            );
            INSERT INTO "DailyMenus" ("Id", "Date", "IsPublished", "OrderCutoff")
            VALUES ($menuId, '2026-11-03', 1, '10:00:00');
            INSERT INTO "DailyMenuEntries"
                ("Id", "MenuItemId", "InitialStock", "AvailableStock", "Version", "DailyMenuId")
            VALUES ($entryId, $menuId, 7, 4, 3, $menuId);
            INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
            VALUES ('20261103145154_InitialSchema', '10.0.12');
            """;
        command.Parameters.AddWithValue("$menuId", menuId.ToString());
        command.Parameters.AddWithValue("$entryId", entryId.ToString());
        await command.ExecuteNonQueryAsync();
    }
}
