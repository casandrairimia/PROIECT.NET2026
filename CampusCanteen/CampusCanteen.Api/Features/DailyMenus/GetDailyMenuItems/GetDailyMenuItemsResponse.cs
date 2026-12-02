using CampusCanteen.Api.Domain.MenuItems;

namespace CampusCanteen.Api.Features.DailyMenus.GetDailyMenuItems;

public sealed record GetDailyMenuItemsResponse(
    IReadOnlyList<MenuCatalogEntry> Items,
    int TotalCount,
    int Page,
    int PageSize,
    int TotalPages);
