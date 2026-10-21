namespace CampusCanteen.Api.Domain.MenuItems;

public sealed class MenuItem
{
    public const int MaxNameLength = 100;
    public const int MaxDescriptionLength = 500;

    public Guid Id { get; }
    public string Title { get; private set; }
    public string Name => Title;
    public string Description { get; private set; }
    public decimal Price { get; private set; }
    public IReadOnlyList<string> Ingredients { get; }
    public IReadOnlyList<string> Allergens { get; }

    public MenuItem(
        Guid id,
        string title,
        string? description,
        decimal price,
        string[] ingredients,
        string[] allergens)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException("Menu item ID cannot be empty.", nameof(id));
        }

        var details = ValidateDetails(title, description, price);
        ValidateIngredients(ingredients);
        ValidateAllergens(allergens);

        Id = id;
        Title = details.Title;
        Description = details.Description;
        Price = details.Price;
        Ingredients = Array.AsReadOnly(ingredients.ToArray());
        Allergens = Array.AsReadOnly(allergens.ToArray());
    }

    public void UpdateDetails(string name, string? description, decimal price)
    {
        var details = ValidateDetails(name, description, price);

        Title = details.Title;
        Description = details.Description;
        Price = details.Price;
    }

    private static (string Title, string Description, decimal Price) ValidateDetails(
        string title,
        string? description,
        decimal price)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException("Name is required.", nameof(title));
        }

        string normalizedTitle = title.Trim();
        string normalizedDescription = (description ?? string.Empty).Trim();

        if (normalizedTitle.Length > MaxNameLength)
        {
            throw new ArgumentException(
                $"Name cannot exceed {MaxNameLength} characters.",
                nameof(title));
        }

        if (normalizedDescription.Length > MaxDescriptionLength)
        {
            throw new ArgumentException(
                $"Description cannot exceed {MaxDescriptionLength} characters.",
                nameof(description));
        }

        decimal normalizedPrice = decimal.Round(price, 2);

        if (normalizedPrice <= 0)
        {
            throw new ArgumentException(
                "Price must be greater than zero.",
                nameof(price));
        }

        return (normalizedTitle, normalizedDescription, normalizedPrice);
    }

    private static void ValidateIngredients(string[] ingredients)
    {
        ArgumentNullException.ThrowIfNull(ingredients);

        if (ingredients.Length == 0 ||
            ingredients.Any(string.IsNullOrWhiteSpace))
        {
            throw new ArgumentException(
                "At least one valid ingredient is required.",
                nameof(ingredients));
        }
    }

    private static void ValidateAllergens(string[] allergens)
    {
        ArgumentNullException.ThrowIfNull(allergens);

        if (allergens.Any(string.IsNullOrWhiteSpace))
        {
            throw new ArgumentException(
                "Allergens cannot contain blank values.",
                nameof(allergens));
        }
    }
}