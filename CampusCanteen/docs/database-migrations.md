# SQLite database migrations

The database schema is managed exclusively through EF Core migrations. On
startup, the application applies pending migrations with `MigrateAsync`; it does
not use `EnsureCreated`, which does not update an existing schema.

## New database

On first startup, EF Core applies the entire migration chain, from
`InitialSchema` through `AddOrderNotifications`. Subsequent startups read
`__EFMigrationsHistory` and apply any pending migrations. The .NET 11
upgrade preserves the existing schema and its migration history.
See the [validation on populated SQLite databases](dotnet-11.md#verificarea-bazei-populate).

## Existing database created with `EnsureCreated`

Before starting this version for the first time:

1. Stop the application and back up the SQLite database file.
2. Verify that the database has the pre-orders schema: `DailyMenus`,
   `DailyMenuEntries`, `MenuItems`, and `PickupWindows`, with the structure
   created by the previous application version.
3. Mark the initial migration as applied without running `InitialSchema` over
   the existing tables:

```sql
CREATE TABLE IF NOT EXISTS "__EFMigrationsHistory" (
    "MigrationId" TEXT NOT NULL CONSTRAINT "PK___EFMigrationsHistory" PRIMARY KEY,
    "ProductVersion" TEXT NOT NULL
);

INSERT OR IGNORE INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261103145154_InitialSchema', '10.0.12');
```

4. Start the application. `AddOrderPersistence` will add the order tables while
   preserving the existing menu data.

Do not mark the initial migration as applied if the database schema does not
match the previous model. Compare and update the schema separately before
baselining it.
