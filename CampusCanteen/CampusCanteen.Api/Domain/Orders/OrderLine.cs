namespace CampusCanteen.Api.Domain.Orders;

public sealed class OrderLine
{
    public Guid Id { get; private set; }
    public Guid DailyMenuEntryId { get; private set; }
    public int Quantity { get; private set; }
    public decimal UnitPrice { get; private set; }
    public decimal Subtotal { get; private set; }

    public OrderLine(Guid id, Guid dailyMenuEntryId, int quantity, decimal unitPrice)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("Order line ID cannot be empty.", nameof(id));

        if (dailyMenuEntryId == Guid.Empty)
            throw new ArgumentException("Daily menu entry ID cannot be empty.", nameof(dailyMenuEntryId));

        if (quantity <= 0)
            throw new ArgumentOutOfRangeException(nameof(quantity), "Quantity must be positive.");

        if (unitPrice <= 0)
            throw new ArgumentOutOfRangeException(nameof(unitPrice), "Unit price must be positive.");

        decimal subtotal;
        try
        {
            subtotal = checked(quantity * unitPrice);
        }
        catch (OverflowException ex)
        {
            throw new ArgumentException("The order line total is too large.", nameof(unitPrice), ex);
        }

        Id = id;
        DailyMenuEntryId = dailyMenuEntryId;
        Quantity = quantity;
        UnitPrice = unitPrice;
        Subtotal = subtotal;
    }
}
