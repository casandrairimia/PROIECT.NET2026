namespace CampusCanteen.Api.Features.DailyMenus.UpdateDailyMenu;

public sealed record UpdateDailyMenuEntryCommand(Guid MenuItemId, int InitialStock);
