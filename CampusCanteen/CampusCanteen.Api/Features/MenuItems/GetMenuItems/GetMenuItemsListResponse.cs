namespace CampusCanteen.Api.Features.MenuItems.GetMenuItems;

public sealed record GetMenuItemsListResponse(IReadOnlyList<GetMenuItemsResponse> Items);
