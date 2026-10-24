namespace CampusCanteen.Api.Features.MenuItems.CreateMenuItem;

public sealed record CreateMenuItemRequest(
    string Title,
    string Description,
    decimal Price,
    string[] Ingredients,
    string[] Allergens
);
