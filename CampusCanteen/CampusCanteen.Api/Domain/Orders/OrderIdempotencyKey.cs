using CampusCanteen.Api.Domain.Common;
namespace CampusCanteen,Api.Domain.Orders;
public sealed class OrderIdempotencyKey
{
    public const int MaxLength = 100;
    public Guid StudentId { get; private set; }
    public string Key { get; private set; } = null!;
    public string RequestHash { get; private set; } = null!;
    public Guid OrderId { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    private OrderIdempotencyKey() { }

    public static Result<OrderIdempotencyKey> Create(Guid studentId, string key, string requestHash,
        Guid orderId, DateTimeOffset createdAt)
    {
        if (string.IsNullOrWhiteSpace(key) || key.Length > MaxLength || key.Any(char.IsControl))
            return Result<OrderIdempotencyKey>.Failure(Error.Validation(
                "Order.InvalidIdempotencyKey", "Cheia de idempotency trebuie să aiba 1-100 caractere."));
        return new OrderIdempotencyKey { StudentId = studentId, Key = key, RequestHash = requestHash,
            OrderId = orderId, CreatedAt = createdAt };
    }
}