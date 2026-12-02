namespace CampusCanteen.Api.Features.MenuItems.UpdateMenuItem;

public sealed record UpdateMenuItemCommand(
    Guid Id,
    string Name,
    string? Description,
    decimal Price,
    string? ImageUrl = null);
