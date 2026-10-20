namespace CampusCanteen.Api.Features.DailyMenus.GetDailyMenuById;

public sealed record GetDailyMenuByIdResponse(
    Guid Id,
    DateOnly Date,
    TimeOnly OrderCutoff,
    bool IsPublished,
    IReadOnlyList<DailyMenuEntryResponse> Entries
);