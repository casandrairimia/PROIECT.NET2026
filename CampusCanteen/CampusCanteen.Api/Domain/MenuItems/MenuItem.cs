using CampusCanteen.Api.Domain.Common;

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

    private MenuItem(
        Guid id,
        string title,
        string description,
        decimal price,
        string[] ingredients,
        string[] allergens)
    {
        Id = id;
        Title = title;
        Description = description;
        Price = price;

        Ingredients = Array.AsReadOnly(ingredients.ToArray());
        Allergens = Array.AsReadOnly(allergens.ToArray());
    }

    public static Result<MenuItem> Create(
        string title,
        string? description,
        decimal price,
        string[]? ingredients,
        string[]? allergens)
    {
        Guid id = Guid.NewGuid();
        if (id == Guid.Empty)
        {
            return Result<MenuItem>.Failure(
                Error.Validation(
                    "MenuItem.EmptyId",
                    "Id cannot be empty."
                )
            );
        }

        var details = ValidateDetails(title, description, price);

        if (details.IsFailure)
        {
            return Result<MenuItem>.Failure(details.Error);
        }

        var ingredientsResult = ValidateIngredients(ingredients);

        if (ingredientsResult.IsFailure)
        {
            return Result<MenuItem>.Failure(ingredientsResult.Error);
        }

        var allergensResult = ValidateAllergens(allergens);

        if (allergensResult.IsFailure)
        {
            return Result<MenuItem>.Failure(allergensResult.Error);
        }

        MenuItem item = new MenuItem(
            id,
            details.Value.Title,
            details.Value.Description,
            details.Value.Price,
            ingredients!,
            allergens!
        );

        return Result<MenuItem>.Success(item);
    }
    public Result<bool> UpdateDetails(string name, string? description, decimal price)
    {
        var details = ValidateDetails(name, description, price);
        if (details.IsFailure)
        {
            return Result<bool>.Failure(details.Error);
        }
        Title = details.Value.Title;
        Description = details.Value.Description;
        Price = details.Value.Price;
        return Result<bool>.Success(true);
    }

    private static Result<(string Title,string Description, decimal Price)> ValidateDetails(
        string title,
        string? description,
        decimal price)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            return Result<(string, string, decimal)>.Failure(Error.Validation("MenuItem.EmptyTitle",
                "Items must have a name"));
        }

        string normalizedTitle = title.Trim();
        string normalizedDescription = (description ?? string.Empty).Trim();

        if (normalizedTitle.Length > MaxNameLength)
        {
            return Result<(string, string, decimal)>.Failure(Error.Validation("MenuItem.MaxNameLength",
                $"Name cannot exceed {MaxNameLength} characters."
                ));
        }

        if (normalizedDescription.Length > MaxDescriptionLength)
        {
            return Result<(string, string, decimal)>.Failure(Error.Validation(
                "MenuItem.MaxDescriptionLength",
                $"Description cannot exceed {MaxDescriptionLength} characters."
                ));
        }

        decimal normalizedPrice = decimal.Round(price, 2);

        if (normalizedPrice <= 0)
        {
            return Result<(string, string, decimal)>.Failure(Error.Validation("MenuItem.NormalizedPrice",
                "Price must be greater than zero."));
        }

        return Result<(string,string,decimal)>.Success((normalizedTitle,normalizedDescription,normalizedPrice));
    }

    private static Result<bool> ValidateIngredients(string[]? ingredients)
    {
        if (ingredients is null)
            return Result<bool>.Failure(Error.Validation("MenuItem.NullIngredients", "Ingredients cannot be null."));

        if (ingredients.Length == 0 ||
            ingredients.Any(string.IsNullOrWhiteSpace))
        {
            return Result<bool>.Failure(Error.Validation("MenuItem.EmptyIngredients",
                "At least one valid ingredient is required."));
        }
        return Result<bool>.Success(true);
    }

    private static Result<bool> ValidateAllergens(string[]? allergens)
    {
        if (allergens is null)
            return Result<bool>.Failure(Error.Validation("MenuItem.NullAllergens", "Allergens cannot be null."));

        if (allergens.Any(string.IsNullOrWhiteSpace))
        {
            return Result<bool>.Failure(Error.Validation("MenuItem.EmptyAllergens",
                "Allergens cannot contain empty values."));
        }
        return Result<bool>.Success(true);
    }
}
