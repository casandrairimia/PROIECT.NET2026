namespace CampusCanteen.Api.Features.MenuItems.GetMenuItemById;

public record GetMenuItemByIdResponse(
    Guid Id,
    string Title,
    string Description,
    decimal Price,
    IReadOnlyList<string> Ingredients,
    IReadOnlyList<string> Allergens,
    string? ImageUrl
);
