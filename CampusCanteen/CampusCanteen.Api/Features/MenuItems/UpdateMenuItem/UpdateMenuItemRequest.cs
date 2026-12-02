namespace CampusCanteen.Api.Features.MenuItems.UpdateMenuItem;

public sealed record UpdateMenuItemRequest(string Name, string Description, decimal Price, string? ImageUrl = null);
