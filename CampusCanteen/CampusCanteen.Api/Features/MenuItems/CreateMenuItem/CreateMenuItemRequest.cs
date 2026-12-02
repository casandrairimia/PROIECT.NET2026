namespace CampusCanteen.Api.Features.MenuItems.CreateMenuItem;

public record CreateMenuItemRequest(
    string Title,
    string Description,
    decimal Price,
    string[] Ingredients,
    string[] Allergens,
    string? ImageUrl = null
);
