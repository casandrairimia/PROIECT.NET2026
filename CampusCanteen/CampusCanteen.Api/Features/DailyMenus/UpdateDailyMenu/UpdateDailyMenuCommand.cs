namespace CampusCanteen.Api.Features.DailyMenus.UpdateDailyMenu;

public sealed record UpdateDailyMenuCommand(
    Guid Id,
    DateOnly Date,
    TimeOnly OrderCutoff,
    IReadOnlyList<UpdateDailyMenuEntryCommand?>? Entries);
