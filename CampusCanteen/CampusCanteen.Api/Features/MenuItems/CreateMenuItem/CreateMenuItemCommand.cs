namespace CampusCanteen.Api.Features.MenuItems.CreateMenuItem;

// Colectiile sunt nullable doar pentru ca JSON-ul poate contine "null";
// domeniul respinge valoarea (ArgumentNullException), ca inainte de refactorizare.
public sealed record CreateMenuItemCommand(
    string Title,
    string Description,
    decimal Price,
    IReadOnlyList<string>? Ingredients,
    IReadOnlyList<string>? Allergens
);
