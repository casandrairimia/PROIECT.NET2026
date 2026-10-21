namespace CampusCanteen.Api.Domain.MenuItems;

public class MenuItem
{
    public const int MaxNameLength = 100;
    public const int MaxDescriptionLength = 500;

    public Guid Id { get; private set; }
    public string Name { get; private set; }
    public string Description { get; private set; }
    public decimal Price { get; private set; }

    public MenuItem(Guid id, string name, string description, decimal price)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException("Menu item ID cannot be empty.");
        }

        Validate(name, description, price);

        Id = id;
        Name = name.Trim();
        Description = (description ?? string.Empty).Trim();
        Price = decimal.Round(price, 2);
    }

    public void UpdateDetails(string name, string description, decimal price)
    {
        // validăm înainte de a modifica: la eșec starea rămâne neschimbată
        Validate(name, description, price);

        Name = name.Trim();
        Description = (description ?? string.Empty).Trim();
        Price = decimal.Round(price, 2);
    }

    private static void Validate(string name, string description, decimal price)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Name is required.");
        }

        if (name.Trim().Length > MaxNameLength)
        {
            throw new ArgumentException($"Name cannot exceed {MaxNameLength} characters.");
        }

        if ((description ?? string.Empty).Trim().Length > MaxDescriptionLength)
        {
            throw new ArgumentException($"Description cannot exceed {MaxDescriptionLength} characters.");
        }

        if (price <= 0)
        {
            throw new ArgumentException("Price must be greater than zero.");
        }
    }
}