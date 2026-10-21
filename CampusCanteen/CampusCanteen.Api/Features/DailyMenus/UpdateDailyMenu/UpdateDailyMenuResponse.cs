namespace CampusCanteen.Api.Features.DailyMenus.UpdateDailyMenu;

public sealed record UpdateDailyMenuResponse(
    Guid Id,
    DateOnly Date,
    TimeOnly OrderCutoff,
    bool IsPublished,
    IReadOnlyList<UpdateDailyMenuEntryResponse> Entries
);