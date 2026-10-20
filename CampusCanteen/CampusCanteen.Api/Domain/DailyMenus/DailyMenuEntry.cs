namespace CampusCanteen.Api.Domain.DailyMenus;

public sealed class DailyMenuEntry
{
    public Guid Id { get; private set; }
    public Guid MenuItemId { get; private set; }
    public int InitialStock { get; private set; }
    public int AvailableStock { get; private set; }
    public long Version { get; private set; }

    public DailyMenuEntry(Guid id, Guid menuItemId, int initialStock)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException("Entry ID cannot be empty.");
        }

        if (menuItemId == Guid.Empty)
        {
            throw new ArgumentException("MenuItem ID cannot be empty.");
        }

        if (initialStock < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(initialStock));
        }

        Id = id;
        MenuItemId = menuItemId;
        InitialStock = initialStock;
        AvailableStock = initialStock;
        Version = 0;
    }
    
    public void Reserve(int quantity)
    {
        if (quantity <= 0)
            throw new ArgumentException("Quantity must be positive.");

        if (quantity > AvailableStock)
            throw new InvalidOperationException("Insufficient stock.");

        AvailableStock -= quantity;
        Version++;
    }
    
    public void Release(int quantity)
    {
        if (quantity <= 0)
            throw new ArgumentException("Quantity must be positive.");

        if (quantity > InitialStock - AvailableStock)
            throw new InvalidOperationException(
                "Cannot release more portions than reserved.");

        AvailableStock += quantity;
        Version++;
    }
}