namespace CampusCanteen.Api.Features.DailyMenus.CreateDailyMenu;

public sealed record CreateDailyMenuCommand(DateOnly Date, TimeOnly OrderCutoff);
