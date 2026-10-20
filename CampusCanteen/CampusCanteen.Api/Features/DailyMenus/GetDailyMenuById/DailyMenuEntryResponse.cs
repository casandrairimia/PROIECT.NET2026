namespace CampusCanteen.Api.Features.DailyMenus.GetDailyMenuById;

public sealed record DailyMenuEntryResponse(
    Guid Id,
    Guid MenuItemId,
    int InitialStock,
    int AvailableStock,
    long Version
);