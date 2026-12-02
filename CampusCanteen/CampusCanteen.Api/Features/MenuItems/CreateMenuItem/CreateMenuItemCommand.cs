namespace CampusCanteen.Api.Features.MenuItems.CreateMenuItem;

public sealed record CreateMenuItemCommand(
    string Title,
    string? Description,
    decimal Price,
    IReadOnlyList<string>? Ingredients,
    IReadOnlyList<string>? Allergens,
    string? ImageUrl = null);
