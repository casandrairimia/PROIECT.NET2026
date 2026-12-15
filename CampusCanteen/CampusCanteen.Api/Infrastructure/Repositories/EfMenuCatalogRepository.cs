using System.Text.Json;
using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Domain.MenuItems;
using CampusCanteen.Api.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace CampusCanteen.Api.Infrastructure.Repositories;

public sealed class EfMenuCatalogRepository(CampusCanteenDbContext db) : IMenuCatalogRepository
{
    private const string FromClause = """
        FROM DailyMenuEntries AS e
        INNER JOIN MenuItems AS i ON i.Id = e.MenuItemId
        WHERE e.DailyMenuId = $menuId
          AND ($search IS NULL OR instr(normalize_text(i.Title), $search) > 0)
          AND ($availableOnly = 0 OR e.AvailableStock > 0)
          AND NOT EXISTS (
              SELECT 1
              FROM json_each(i.Allergens) AS itemAllergen
              INNER JOIN json_each($allergens) AS excludedAllergen
                  ON normalize_text(itemAllergen.value) = excludedAllergen.value)
        """;

    public async Task<MenuCatalogPage?> GetDailyMenuItemsAsync(
        Guid dailyMenuId,
        bool includeDrafts,
        string? search,
        bool availableOnly,
        IReadOnlyList<string> excludedAllergens,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        if (!await db.DailyMenus.AsNoTracking()
                .AnyAsync(menu => menu.Id == dailyMenuId && (includeDrafts || menu.IsPublished), cancellationToken))
            return null;

        var parameters = CreateParameters(dailyMenuId, search, availableOnly, excludedAllergens);
        var countSql = $"""
            SELECT COUNT(*) AS Value
            {FromClause}
            """;
        var totalCount = await db.Database.SqlQueryRaw<int>(countSql, parameters)
            .SingleAsync(cancellationToken);

        var pageParameters = CreateParameters(dailyMenuId, search, availableOnly, excludedAllergens)
            .Concat([
                new SqliteParameter("$limit", pageSize),
                new SqliteParameter("$offset", ((long)page - 1) * pageSize)
            ]).ToArray();
        var itemsSql = $"""
            SELECT i.Id, e.Id AS EntryId, i.Title AS Name, i.Description, i.Price,
                   i.Ingredients, i.Allergens, i.ImageUrl,
                   e.InitialStock, e.AvailableStock
            {FromClause}
            ORDER BY normalize_text(i.Title), i.Title COLLATE NOCASE, i.Id
            LIMIT $limit OFFSET $offset
            """;

        var rows = await db.Database.SqlQueryRaw<MenuCatalogRow>(itemsSql, pageParameters)
            .ToListAsync(cancellationToken);
        var items = rows.Select(row => new MenuCatalogEntry(
                row.Id,
                row.EntryId,
                row.Name,
                row.Description,
                row.Price,
                DeserializeList(row.Ingredients),
                DeserializeList(row.Allergens),
                row.ImageUrl,
                row.InitialStock,
                row.AvailableStock))
            .ToArray();

        return new MenuCatalogPage(Array.AsReadOnly(items), totalCount);
    }

    private static SqliteParameter[] CreateParameters(
        Guid menuId,
        string? search,
        bool availableOnly,
        IReadOnlyList<string> excludedAllergens) =>
    [
        new("$menuId", menuId),
        new("$search", (object?)(search is null ? null : SearchText.Normalize(search)) ?? DBNull.Value),
        new("$availableOnly", availableOnly ? 1 : 0),
        new("$allergens", JsonSerializer.Serialize(excludedAllergens.Select(SearchText.Normalize)))
    ];

    private static IReadOnlyList<string> DeserializeList(string json) =>
        Array.AsReadOnly(JsonSerializer.Deserialize<string[]>(json) ?? []);

    public sealed class MenuCatalogRow
    {
        public MenuCatalogRow() { }

        public Guid Id { get; set; }
        public Guid EntryId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public string Ingredients { get; set; } = "[]";
        public string Allergens { get; set; } = "[]";
        public string? ImageUrl { get; set; }
        public int InitialStock { get; set; }
        public int AvailableStock { get; set; }
    }
}
