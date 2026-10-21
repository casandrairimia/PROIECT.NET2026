namespace CampusCanteen.Api.Features.DailyMenus.GetDailyMenus;

public sealed record GetDailyMenusEntryResponse(
    Guid Id,
    Guid MenuItemId,
    int InitialStock,
    int AvailableStock,
    long Version);