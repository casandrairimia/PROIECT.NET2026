using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Domain.Orders;

namespace CampusCanteen.Api.Tests.Fakes;

public sealed class FakeOrderRepository(params Order[] orders) : IOrderRepository
{
    private readonly Dictionary<Guid, Order> _orders = orders.ToDictionary(order => order.Id);
    public Error? UpdateFailure { get; init; }
    public IReadOnlyList<Order> Orders => Array.AsReadOnly(_orders.Values.ToArray());

    public Task<Result<bool>> AddAsync(Order order, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(_orders.TryAdd(order.Id, order)
            ? Result<bool>.Success(true)
            : Result<bool>.Failure(Error.Conflict("Order.DuplicateId", "Order with this ID already exists.")));
    }

    public Task<Order?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(_orders.GetValueOrDefault(id));
    }

    public Task<IReadOnlyList<Order>> GetByStudentIdAsync(Guid studentId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult<IReadOnlyList<Order>>(
            Array.AsReadOnly(_orders.Values.Where(order => order.StudentId == studentId).ToArray()));
    }

    public Task<IReadOnlyList<Order>> GetByPickupWindowIdAsync(Guid pickupWindowId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult<IReadOnlyList<Order>>(
            Array.AsReadOnly(_orders.Values.Where(order => order.PickupWindow.Id == pickupWindowId).ToArray()));
    }

    public Task<Result<bool>> UpdateAsync(Order order, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (UpdateFailure is not null)
            return Task.FromResult(Result<bool>.Failure(UpdateFailure));
        if (!_orders.ContainsKey(order.Id))
            return Task.FromResult(Result<bool>.Failure(Error.NotFound("Order.NotFound", "Order not found.")));
        _orders[order.Id] = order;
        return Task.FromResult(Result<bool>.Success(true));
    }
}
