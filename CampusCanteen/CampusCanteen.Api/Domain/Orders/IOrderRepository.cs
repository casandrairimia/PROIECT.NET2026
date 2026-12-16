using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Domain.DailyMenus;

namespace CampusCanteen.Api.Domain.Orders;

public interface IOrderRepository
{
    Task<Result<bool>> SaveAsync(Order order, DailyMenu menu,
        PickupWindow pickupWindow,
        OrderIdempotencyKey? idempotencyKey = null, 
        CancellationToken cancellationToken = default);

    // Keyed by daily menu entry ID.
    Task<IReadOnlyDictionary<Guid, OrderedMenuItem>> GetOrderedMenuItemsAsync(
        Guid[] entryIds, CancellationToken cancellationToken);
    Task<Result<Order?>> GetByIdAsync(Guid orderId, CancellationToken cancellationToken = default);
    Task<Result<(IReadOnlyList<Order> Orders, int TotalCount)>> GetOrdersByStudentIdAsync(
        Guid studentId, OrderStatus? status, int page, int pageSize,
        CancellationToken cancellationToken = default);
    Task<Result<Order?>> GetByIdForUpdateAsync(
        Guid orderId,
        CancellationToken cancellationToken = default);
    Task<Result<Order?>> GetByPickupCodeAsync(string pickupCode, bool forUpdate = false,
        CancellationToken cancellationToken = default);
    Task<Result<bool>> SaveChangesAsync(
        CancellationToken cancellationToken = default);
    
    Task<OrderIdempotencyKey?> GetIdempotencyKeyAsync(Guid studentId, string key, CancellationToken ct = default);
    
    void DiscardChanges();
}
