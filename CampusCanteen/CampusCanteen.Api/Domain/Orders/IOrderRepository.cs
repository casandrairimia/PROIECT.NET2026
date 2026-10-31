using CampusCanteen.Api.Domain.Common;

namespace CampusCanteen.Api.Domain.Orders;

public interface IOrderRepository
{
    Task<Result<bool>> AddAsync(Order order, CancellationToken cancellationToken = default);
    Task<Order?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Order>> GetByStudentIdAsync(Guid studentId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Order>> GetByPickupWindowIdAsync(Guid pickupWindowId, CancellationToken cancellationToken = default);
    Task<Result<bool>> UpdateAsync(Order order, CancellationToken cancellationToken = default);
}
