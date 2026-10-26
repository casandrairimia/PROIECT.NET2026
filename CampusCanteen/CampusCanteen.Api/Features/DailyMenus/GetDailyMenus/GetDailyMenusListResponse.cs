namespace CampusCanteen.Api.Features.DailyMenus.GetDailyMenus;

public sealed record GetDailyMenusListResponse(IReadOnlyList<GetDailyMenusResponse> Items);
