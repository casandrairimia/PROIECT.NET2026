using CampusCanteen.Api.Domain.Orders;

namespace CampusCanteen.Api.Tests.Fakes;

public sealed class FakeOrderReadRepository(params Order[] orders) : IOrderReadRepository
{
    private IReadOnlyList<Order> _orders = Array.AsReadOnly(orders.ToArray());
    public IReadOnlyList<Order> Orders => _orders;

    public void Seed(params Order[] values) => _orders = Array.AsReadOnly(values.ToArray());

    public Task<IReadOnlyList<Order>> GetByPickupWindowAsync(
        Guid pickupWindowId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult<IReadOnlyList<Order>>(
            Array.AsReadOnly(_orders.Where(order => order.PickupWindow.Id == pickupWindowId).ToArray()));
    }
}
