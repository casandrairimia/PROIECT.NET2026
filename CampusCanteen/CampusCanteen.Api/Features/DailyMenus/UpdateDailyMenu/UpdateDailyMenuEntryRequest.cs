namespace CampusCanteen.Api.Features.DailyMenus.UpdateDailyMenu;

public sealed record UpdateDailyMenuEntryRequest(
    Guid MenuItemId,
    int InitialStock
);