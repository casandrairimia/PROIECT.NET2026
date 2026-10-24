using CampusCanteen.Api.Domain.Common;

namespace CampusCanteen.Api.Domain.DailyMenus;

public sealed class DailyMenuEntry
{
    public Guid Id { get; private set; }
    public Guid MenuItemId { get; private set; }
    public int InitialStock { get; private set; }
    public int AvailableStock { get; private set; }
    public long Version { get; private set; }

    public static Result<DailyMenuEntry> Create(Guid id, Guid menuItemId, int initialStock)
    {
        if (id == Guid.Empty)
        {
            return Result<DailyMenuEntry>.Failure(Error.Validation("DailyMenuEntry.EmptyId", "Entry ID cannot be empty."));
        }

        if (menuItemId == Guid.Empty)
        {
            return Result<DailyMenuEntry>.Failure(Error.Validation("DailyMenuEntry.EmptyMenuItemId", "MenuItem ID cannot be empty."));
        }

        if (initialStock < 0)
        {
            return Result<DailyMenuEntry>.Failure(Error.Validation("DailyMenuEntry.NegativeStock", "Stock cannot be negative."));
        }

        return Result<DailyMenuEntry>.Success(new DailyMenuEntry(id, menuItemId, initialStock));
    }

    private DailyMenuEntry(Guid id, Guid menuItemId, int initialStock)
    {
        Id = Guid.NewGuid();
        MenuItemId = menuItemId;
        InitialStock = initialStock;
        AvailableStock = initialStock;
        Version = 0;
    }
    
    public Result<bool> Reserve(int quantity)
    {
        if (quantity <= 0)
            return Result<bool>.Failure(Error.Validation("DailyMenuEntry.InvalidQuantity", "Quantity must be positive."));

        if (quantity > AvailableStock)
            return Result<bool>.Failure(Error.Conflict("DailyMenuEntry.InsufficientStock", "Insufficient stock."));

        AvailableStock -= quantity;
        Version++;
        return Result<bool>.Success(true);
    }
    
    public Result<bool> Release(int quantity)
    {
        if (quantity <= 0)
            return Result<bool>.Failure(Error.Validation("DailyMenuEntry.InvalidQuantity", "Quantity must be positive."));

        if (quantity > InitialStock - AvailableStock)
            return Result<bool>.Failure(Error.Conflict("DailyMenuEntry.ExcessRelease", "Cannot release more portions than reserved."));

        AvailableStock += quantity;
        Version++;
        return Result<bool>.Success(true);
    }
    
    public int ReservedCount => InitialStock - AvailableStock;

    public Result<bool> ChangeInitialStock(int newInitialStock)
    {
        if (newInitialStock < 0)
            return Result<bool>.Failure(Error.Validation("DailyMenuEntry.NegativeStock", "Stock cannot be negative."));

        int reserved = ReservedCount;

        if (newInitialStock < reserved)
            return Result<bool>.Failure(Error.Conflict("DailyMenuEntry.StockBelowReserved", $"Stock cannot be lower than the {reserved} portions already reserved."));

        if (newInitialStock == InitialStock)
            return Result<bool>.Success(true);

        InitialStock = newInitialStock;
        AvailableStock = newInitialStock - reserved;
        Version++;
        return Result<bool>.Success(true);
    }
}
