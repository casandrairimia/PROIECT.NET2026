using CampusCanteen.Api.Domain.Orders;

namespace CampusCanteen.Api.Domain.Notifications;

public sealed class OrderNotification
{
    private OrderNotification() { }

    public Guid Id { get; private set; }
    public Guid StudentId { get; private set; }
    public Guid OrderId { get; private set; }
    public long OrderVersion { get; private set; }
    public OrderStatus Status { get; private set; }
    public string Message { get; private set; } = null!;
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? ReadAt { get; private set; }

    internal static OrderNotification ForOrder(Order order, DateTimeOffset now) => new()
    {
        Id = Guid.NewGuid(),
        StudentId = order.StudentId,
        OrderId = order.Id,
        OrderVersion = order.Version,
        Status = order.Status,
        CreatedAt = now,
        Message = order.Status switch
        {
            OrderStatus.Placed => "Comanda ta a fost plasata.",
            OrderStatus.Ready => "Comanda ta este gata de ridicare.",
            OrderStatus.Cancelled => "Comanda ta a fost anulata.",
            OrderStatus.PickedUp => "Comanda ta a fost ridicata.",
            OrderStatus.NoShow => "Comanda ta a fost marcata ca neprezentata.",
            _ => throw new ArgumentOutOfRangeException(nameof(order.Status))
        }
    };
}
