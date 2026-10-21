namespace CampusCanteen.Api.Features.MenuItems.UpdateMenuItem;

public sealed record UpdateMenuItemResponse(Guid Id, string Name, string Description, decimal Price);