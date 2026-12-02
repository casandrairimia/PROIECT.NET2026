namespace CampusCanteen.Api.Features.DailyMenus.GetDailyMenuItems;

public sealed record GetDailyMenuItemsQuery(
    Guid DailyMenuId,
    int Page,
    int PageSize,
    string? Search,
    bool AvailableOnly,
    IReadOnlyList<string>? ExcludedAllergens);
