using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Domain.DailyMenus;
using CampusCanteen.Api.Domain.Orders;

namespace CampusCanteen.Api.Tests.Fakes;

public sealed class FakeOrderRepository(params Order[] orders) : IOrderRepository
{
    private readonly Dictionary<Guid, Order> _orders = orders.ToDictionary(order => order.Id);
    private readonly Dictionary<(Guid StudentId, string Key), OrderIdempotencyKey> _idempotencyKeys = new();
    public Error? UpdateFailure { get; init; }
    public Error? ReadFailure { get; init; }
    public IReadOnlyList<Order> Orders => Array.AsReadOnly(_orders.Values.ToArray());

    public Task<Result<bool>> AddAsync(Order order, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(_orders.TryAdd(order.Id, order)
            ? Result<bool>.Success(true)
            : Result<bool>.Failure(Error.Conflict("Order.DuplicateId", "Order with this ID already exists.")));
    }

    public Task<Result<Order?>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(ReadFailure is null
            ? Result<Order?>.Success(_orders.GetValueOrDefault(id))
            : Result<Order?>.Failure(ReadFailure));
    }

    public Task<Result<Order?>> GetByIdForUpdateAsync(Guid id, CancellationToken cancellationToken = default) =>
        GetByIdAsync(id, cancellationToken);

    public Task<Result<Order?>> GetByPickupCodeAsync(string pickupCode, bool forUpdate = false,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(ReadFailure is null
            ? Result<Order?>.Success(_orders.Values.SingleOrDefault(order => order.PickupCode == pickupCode))
            : Result<Order?>.Failure(ReadFailure));
    }

    public Task<Result<bool>> SaveAsync(Order order, DailyMenu menu, PickupWindow window,
        OrderIdempotencyKey? idempotencyKey = null, CancellationToken cancellationToken = default)
    {
        if (idempotencyKey is not null)
            _idempotencyKeys[(idempotencyKey.StudentId, idempotencyKey.Key)] = idempotencyKey;
        return AddAsync(order, cancellationToken);
    }

    public Task<OrderIdempotencyKey?> GetIdempotencyKeyAsync(Guid studentId, string key,
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        return Task.FromResult(_idempotencyKeys.GetValueOrDefault((studentId, key)));
    }

    public Task<Result<(IReadOnlyList<Order> Orders, int TotalCount)>> GetOrdersByStudentIdAsync(
        Guid studentId, OrderStatus? status, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var matches = _orders.Values.Where(order => order.StudentId == studentId &&
            (!status.HasValue || order.Status == status.Value)).ToArray();
        IReadOnlyList<Order> items = Array.AsReadOnly(matches.Skip((page - 1) * pageSize).Take(pageSize).ToArray());
        return Task.FromResult(Result<(IReadOnlyList<Order>, int)>.Success((items, matches.Length)));
    }

    public Task<Result<bool>> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(UpdateFailure is null ? Result<bool>.Success(true) : Result<bool>.Failure(UpdateFailure));
    }

    public Task<IReadOnlyDictionary<Guid, OrderedMenuItem>> GetOrderedMenuItemsAsync(
        Guid[] entryIds, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyDictionary<Guid, OrderedMenuItem>>(new Dictionary<Guid, OrderedMenuItem>());

    public void DiscardChanges() { }
}
