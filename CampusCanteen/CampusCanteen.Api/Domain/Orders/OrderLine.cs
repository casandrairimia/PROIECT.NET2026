using CampusCanteen.Api.Domain.Common;
using System.Numerics;

namespace CampusCanteen.Api.Domain.Orders;

public sealed class OrderLine
{
    public Guid Id { get; private set; }
    public Guid DailyMenuEntryId { get; private set; }
    public int Quantity { get; private set; }
    public decimal UnitPrice { get; private set; }
    public decimal Subtotal { get; private set; }

    public static Result<OrderLine> Create(Guid id, Guid dailyMenuEntryId, int quantity, decimal unitPrice)
    {
        if (id == Guid.Empty)
            return Result<OrderLine>.Failure(Error.Validation("OrderLine.EmptyId", "Order line ID cannot be empty."));

        if (dailyMenuEntryId == Guid.Empty)
            return Result<OrderLine>.Failure(Error.Validation("OrderLine.EmptyEntryId", "Daily menu entry ID cannot be empty."));

        if (quantity <= 0)
            return Result<OrderLine>.Failure(Error.Validation("OrderLine.InvalidQuantity", "Quantity must be positive."));

        if (unitPrice <= 0)
            return Result<OrderLine>.Failure(Error.Validation("OrderLine.InvalidPrice", "Unit price must be positive."));

        // Compare the exact product before decimal multiplication can overflow.
        var bits = decimal.GetBits(unitPrice);
        var coefficient = (BigInteger)(uint)bits[0]
            + ((BigInteger)(uint)bits[1] << 32)
            + ((BigInteger)(uint)bits[2] << 64);
        var scale = (bits[3] >> 16) & 0xff;
        var maximum = (BigInteger.One << 96) - 1;
        if (coefficient * quantity > maximum * BigInteger.Pow(10, scale))
            return Result<OrderLine>.Failure(Error.Validation("OrderLine.TotalTooLarge", "The order line total is too large."));

        return Result<OrderLine>.Success(new OrderLine(id, dailyMenuEntryId, quantity, unitPrice));
    }

    private OrderLine(Guid id, Guid dailyMenuEntryId, int quantity, decimal unitPrice)
    {
        Id = Guid.NewGuid();
        DailyMenuEntryId = dailyMenuEntryId;
        Quantity = quantity;
        UnitPrice = unitPrice;
        Subtotal = quantity * unitPrice;
    }
}
