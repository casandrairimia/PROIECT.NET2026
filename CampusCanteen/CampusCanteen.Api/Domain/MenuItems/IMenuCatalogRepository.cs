namespace CampusCanteen.Api.Domain.MenuItems;

public interface IMenuCatalogRepository
{
    Task<MenuCatalogPage?> GetDailyMenuItemsAsync(
        Guid dailyMenuId,
        bool includeDrafts,
        string? search,
        bool availableOnly,
        IReadOnlyList<string> excludedAllergens,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);
}

public sealed record MenuCatalogPage(IReadOnlyList<MenuCatalogEntry> Items, int TotalCount);

public sealed record MenuCatalogEntry(
    Guid Id,
    Guid EntryId,
    string Name,
    string Description,
    decimal Price,
    IReadOnlyList<string> Ingredients,
    IReadOnlyList<string> Allergens,
    string? ImageUrl,
    int InitialStock,
    int AvailableStock);
