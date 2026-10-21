namespace CampusCanteen.Api.Features.DailyMenus.GetDailyMenus;

public sealed record GetDailyMenusResponse(
    Guid Id,
    DateOnly Date,
    TimeOnly OrderCutoff,
    bool IsPublished,
    IReadOnlyList<GetDailyMenusEntryResponse> Entries);