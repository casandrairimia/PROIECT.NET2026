namespace CampusCanteen.Api.Features.DailyMenus.UpdateDailyMenu;

public sealed record UpdateDailyMenuRequest(
    DateOnly Date,
    TimeOnly OrderCutoff,
    List<UpdateDailyMenuEntryRequest>? Entries
);