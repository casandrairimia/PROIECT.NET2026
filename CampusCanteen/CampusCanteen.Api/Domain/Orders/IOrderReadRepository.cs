namespace CampusCanteen.Api.Domain.Orders;

// Orders persistence supplies this read-only contract; kitchen queries never save orders.
public interface IOrderReadRepository
{
    // Return a snapshot with Lines and PickupWindow loaded, filtered by the persisted window ID.
    Task<IReadOnlyList<Order>> GetByPickupWindowAsync(
        Guid pickupWindowId, CancellationToken cancellationToken = default);
}
