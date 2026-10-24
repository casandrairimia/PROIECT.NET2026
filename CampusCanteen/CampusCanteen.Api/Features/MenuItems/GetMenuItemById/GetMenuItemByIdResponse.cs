namespace CampusCanteen.Api.Features.MenuItems.GetMenuItemById;

public sealed record GetMenuItemByIdResponse(
    Guid Id,
    string Title,
    string Description,
    decimal Price,
    IReadOnlyList<string> Ingredients,
    IReadOnlyList<string> Allergens
);
