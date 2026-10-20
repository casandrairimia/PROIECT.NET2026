namespace CampusCanteen.Api.Features.DailyMenus.CreateDailyMenu;

public sealed record CreateDailyMenuResponse(Guid Id, DateOnly Date, TimeOnly OrderCutoff, bool IsPublished);