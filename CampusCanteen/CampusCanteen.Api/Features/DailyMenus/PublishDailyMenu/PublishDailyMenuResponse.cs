namespace CampusCanteen.Api.Features.DailyMenus.PublishDailyMenu;

public record PublishDailyMenuResponse(Guid Id, DateOnly MenuDate, bool IsPublished);