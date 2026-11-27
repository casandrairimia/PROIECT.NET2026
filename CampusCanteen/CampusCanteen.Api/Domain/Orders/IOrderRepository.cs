using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Domain.DailyMenus;

namespace CampusCanteen.Api.Domain.Orders;

public interface IOrderRepository
{
    // Menu and window must be loaded by repositories sharing the same unit of work.
    Task<Result<bool>> SaveAsync(
        Order order,
        DailyMenu menu,
        PickupWindow pickupWindow,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyDictionary<Guid, string>> GetMenuItemNamesAsync(
        Guid[] entryIds, CancellationToken cancellationToken);
    Task<Result<Order?>> GetByIdAsync(Guid orderId, CancellationToken cancellationToken = default);
    Task<Result<(IReadOnlyList<Order> Orders, int TotalCount)>> GetOrdersByStudentIdAsync(
        Guid studentId, OrderStatus? status, int page, int pageSize,
        CancellationToken cancellationToken = default);
    Task<Result<Order?>> GetByIdForUpdateAsync(
        Guid orderId,
        CancellationToken cancellationToken = default);
    Task<Result<bool>> SaveChangesAsync(
        CancellationToken cancellationToken = default);
    
    // Abandons unsaved reservations when any step of placement fails.
    void DiscardChanges();
}
