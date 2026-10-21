namespace CampusCanteen.Api.Features.MenuItems.GetMenuItems;

public sealed record GetMenuItemsResponse(Guid Id, string Name, string Description, decimal Price);