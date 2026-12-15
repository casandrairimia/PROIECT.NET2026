using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CampusCanteen.Api.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261209203000_EnforceUniqueDailyMenuDate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // Pick one menu per date, preferring a published menu with the most orders.
        // Repoint orders and their lines before deleting duplicate menu rows so order history survives.
        migrationBuilder.Sql(
            """
            CREATE TEMP TABLE "__DailyMenuCanonical" (
                "Date" TEXT NOT NULL PRIMARY KEY,
                "CanonicalId" TEXT NOT NULL
            );

            INSERT INTO "__DailyMenuCanonical" ("Date", "CanonicalId")
            SELECT menu."Date",
                   (SELECT candidate."Id"
                    FROM "DailyMenus" AS candidate
                    WHERE candidate."Date" = menu."Date"
                    ORDER BY candidate."IsPublished" DESC,
                             (SELECT COUNT(*) FROM "Orders" AS relatedOrder
                              WHERE relatedOrder."DailyMenuId" = candidate."Id") DESC,
                             candidate."Id"
                    LIMIT 1)
            FROM "DailyMenus" AS menu
            GROUP BY menu."Date"
            HAVING COUNT(*) > 1;

            CREATE TEMP TABLE "__DailyMenuMerge" (
                "DuplicateId" TEXT NOT NULL PRIMARY KEY,
                "CanonicalId" TEXT NOT NULL
            );

            INSERT INTO "__DailyMenuMerge" ("DuplicateId", "CanonicalId")
            SELECT menu."Id", canonical."CanonicalId"
            FROM "DailyMenus" AS menu
            INNER JOIN "__DailyMenuCanonical" AS canonical
                ON canonical."Date" = menu."Date"
            WHERE menu."Id" <> canonical."CanonicalId";

            CREATE TEMP TABLE "__DailyMenuEntryMerge" AS
            SELECT "EntryId", "TargetId", "Date", "MenuItemId", "IncludeInCanonical"
            FROM (
                SELECT entry."Id" AS "EntryId",
                       FIRST_VALUE(entry."Id") OVER (
                           PARTITION BY menu."Date", entry."MenuItemId"
                           ORDER BY menu."IsPublished" DESC,
                           CASE WHEN menu."Id" = COALESCE(merge."CanonicalId", menu."Id") THEN 0 ELSE 1 END,
                           menu."Id",
                           entry."Id"
                       ) AS "TargetId",
                       menu."Date" AS "Date",
                       entry."MenuItemId" AS "MenuItemId",
                       CASE
                           WHEN EXISTS (
                               SELECT 1 FROM "DailyMenus" AS publishedMenu
                               WHERE publishedMenu."Date" = menu."Date"
                                 AND publishedMenu."IsPublished" = 1
                           )
                           AND NOT EXISTS (
                               SELECT 1
                               FROM "DailyMenuEntries" AS publishedEntry
                               INNER JOIN "DailyMenus" AS publishedMenu
                                   ON publishedMenu."Id" = publishedEntry."DailyMenuId"
                               WHERE publishedMenu."Date" = menu."Date"
                                 AND publishedMenu."IsPublished" = 1
                                 AND publishedEntry."MenuItemId" = entry."MenuItemId"
                           ) THEN 0
                           ELSE 1
                       END AS "IncludeInCanonical"
                FROM "DailyMenuEntries" AS entry
                INNER JOIN "DailyMenus" AS menu
                    ON menu."Id" = entry."DailyMenuId"
                LEFT JOIN "__DailyMenuMerge" AS merge
                    ON merge."DuplicateId" = menu."Id"
                WHERE menu."Date" IN (SELECT "Date" FROM "__DailyMenuCanonical")
            );

            -- A draft-only item must not become visible through the published canonical menu.
            -- Its waitlist alerts are no longer actionable because that item is not on the published menu.
            DELETE FROM "StockWaitlist"
            WHERE "DailyMenuEntryId" IN (
                SELECT "EntryId" FROM "__DailyMenuEntryMerge"
                WHERE "IncludeInCanonical" = 0
            );

            -- Merge waitlist subscriptions to one row per student and resulting entry.
            DELETE FROM "StockWaitlist"
            WHERE "Id" IN (
                SELECT "Id"
                FROM (
                    SELECT waitlist."Id" AS "Id",
                           ROW_NUMBER() OVER (
                               PARTITION BY waitlist."StudentId", entryMerge."TargetId"
                               ORDER BY waitlist."EnrolledAt", waitlist."Id"
                           ) AS "RowNumber"
                    FROM "StockWaitlist" AS waitlist
                    INNER JOIN "__DailyMenuEntryMerge" AS entryMerge
                        ON entryMerge."EntryId" = waitlist."DailyMenuEntryId"
                )
                WHERE "RowNumber" > 1
            );

            UPDATE "StockWaitlist"
            SET "DailyMenuEntryId" = (
                SELECT entryMerge."TargetId"
                FROM "__DailyMenuEntryMerge" AS entryMerge
                WHERE entryMerge."EntryId" = "StockWaitlist"."DailyMenuEntryId"
            )
            WHERE "DailyMenuEntryId" IN (
                SELECT "EntryId" FROM "__DailyMenuEntryMerge"
                WHERE "EntryId" <> "TargetId"
            );

            UPDATE "OrderLines"
            SET "DailyMenuEntryId" = (
                SELECT entryMerge."TargetId"
                FROM "__DailyMenuEntryMerge" AS entryMerge
                WHERE entryMerge."EntryId" = "OrderLines"."DailyMenuEntryId"
            )
            WHERE "DailyMenuEntryId" IN (
                SELECT "EntryId" FROM "__DailyMenuEntryMerge"
                WHERE "EntryId" <> "TargetId"
            );

            UPDATE "Orders"
            SET "DailyMenuId" = (
                SELECT merge."CanonicalId"
                FROM "__DailyMenuMerge" AS merge
                WHERE merge."DuplicateId" = "Orders"."DailyMenuId"
            )
            WHERE "DailyMenuId" IN (SELECT "DuplicateId" FROM "__DailyMenuMerge");

            -- Preserve all reserved portions from published menus. Draft stock must not inflate
            -- the published menu. When all duplicates are drafts, their stock is combined.
            UPDATE "DailyMenuEntries"
            SET "InitialStock" = (
                    SELECT SUM(source."InitialStock")
                    FROM "__DailyMenuEntryMerge" AS entryMerge
                    INNER JOIN "DailyMenuEntries" AS source
                        ON source."Id" = entryMerge."EntryId"
                    INNER JOIN "DailyMenus" AS sourceMenu
                        ON sourceMenu."Id" = source."DailyMenuId"
                    WHERE entryMerge."TargetId" = "DailyMenuEntries"."Id"
                      AND (sourceMenu."IsPublished" = 1 OR NOT EXISTS (
                          SELECT 1 FROM "DailyMenus" AS publishedMenu
                          WHERE publishedMenu."Date" = entryMerge."Date"
                            AND publishedMenu."IsPublished" = 1
                      ))
                ),
                "AvailableStock" = (
                    SELECT SUM(source."AvailableStock")
                    FROM "__DailyMenuEntryMerge" AS entryMerge
                    INNER JOIN "DailyMenuEntries" AS source
                        ON source."Id" = entryMerge."EntryId"
                    INNER JOIN "DailyMenus" AS sourceMenu
                        ON sourceMenu."Id" = source."DailyMenuId"
                    WHERE entryMerge."TargetId" = "DailyMenuEntries"."Id"
                      AND (sourceMenu."IsPublished" = 1 OR NOT EXISTS (
                          SELECT 1 FROM "DailyMenus" AS publishedMenu
                          WHERE publishedMenu."Date" = entryMerge."Date"
                            AND publishedMenu."IsPublished" = 1
                      ))
                ),
                "Version" = (
                    SELECT MAX(source."Version") + 1
                    FROM "__DailyMenuEntryMerge" AS entryMerge
                    INNER JOIN "DailyMenuEntries" AS source
                        ON source."Id" = entryMerge."EntryId"
                    INNER JOIN "DailyMenus" AS sourceMenu
                        ON sourceMenu."Id" = source."DailyMenuId"
                    WHERE entryMerge."TargetId" = "DailyMenuEntries"."Id"
                      AND (sourceMenu."IsPublished" = 1 OR NOT EXISTS (
                          SELECT 1 FROM "DailyMenus" AS publishedMenu
                          WHERE publishedMenu."Date" = entryMerge."Date"
                            AND publishedMenu."IsPublished" = 1
                      ))
                )
            WHERE "Id" IN (
                SELECT "TargetId" FROM "__DailyMenuEntryMerge"
                WHERE "IncludeInCanonical" = 1
            );

            UPDATE "DailyMenuEntries"
            SET "DailyMenuId" = (
                SELECT canonical."CanonicalId"
                FROM "__DailyMenuCanonical" AS canonical
                WHERE canonical."Date" = (
                    SELECT entryMerge."Date"
                    FROM "__DailyMenuEntryMerge" AS entryMerge
                    WHERE entryMerge."TargetId" = "DailyMenuEntries"."Id"
                    LIMIT 1
                )
            )
            WHERE "Id" IN (
                SELECT "TargetId" FROM "__DailyMenuEntryMerge"
                WHERE "IncludeInCanonical" = 1
            );

            DELETE FROM "DailyMenuEntries"
            WHERE "Id" IN (
                SELECT "EntryId" FROM "__DailyMenuEntryMerge"
                WHERE "EntryId" <> "TargetId" OR "IncludeInCanonical" = 0
            );

            UPDATE "DailyMenus"
            SET "IsPublished" = (
                    SELECT MAX(menu."IsPublished")
                    FROM "DailyMenus" AS menu
                    WHERE menu."Date" = "DailyMenus"."Date"
                ),
                "OrderCutoff" = COALESCE(
                    (SELECT MIN(menu."OrderCutoff")
                     FROM "DailyMenus" AS menu
                     WHERE menu."Date" = "DailyMenus"."Date"
                       AND menu."IsPublished" = 1),
                    (SELECT MIN(menu."OrderCutoff")
                     FROM "DailyMenus" AS menu
                     WHERE menu."Date" = "DailyMenus"."Date")
                )
            WHERE "Id" IN (SELECT "CanonicalId" FROM "__DailyMenuCanonical");

            DELETE FROM "DailyMenus"
            WHERE "Id" IN (SELECT "DuplicateId" FROM "__DailyMenuMerge");

            DROP TABLE "__DailyMenuEntryMerge";
            DROP TABLE "__DailyMenuMerge";
            DROP TABLE "__DailyMenuCanonical";
            """);

        migrationBuilder.CreateIndex(
            name: "IX_DailyMenus_Date",
            table: "DailyMenus",
            column: "Date",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_DailyMenus_Date",
            table: "DailyMenus");
    }
}
