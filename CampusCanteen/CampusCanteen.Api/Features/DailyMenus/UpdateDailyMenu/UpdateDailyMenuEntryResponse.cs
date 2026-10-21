namespace CampusCanteen.Api.Features.DailyMenus.UpdateDailyMenu;

public sealed record UpdateDailyMenuEntryResponse(
    Guid Id,
    Guid MenuItemId,
    int InitialStock,
    int AvailableStock,
    long Version
);