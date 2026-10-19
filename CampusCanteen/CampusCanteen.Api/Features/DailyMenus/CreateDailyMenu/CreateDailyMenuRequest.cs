namespace CampusCanteen.Api.Features.DailyMenus.CreateDailyMenu;

public sealed record CreateDailyMenuRequest(DateOnly Date, TimeOnly OrderCutoff);