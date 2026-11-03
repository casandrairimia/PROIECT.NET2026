using CampusCanteen.Api.Domain.Orders;
using CampusCanteen.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CampusCanteen.Api.Infrastructure.Repositories;

public sealed class EfKitchenOrderReadRepository(CampusCanteenDbContext db) : IOrderReadRepository
{
    public async Task<IReadOnlyList<Order>> GetByPickupWindowAsync(
        Guid pickupWindowId, CancellationToken cancellationToken = default)
    {
        var orders = await db.Orders.AsNoTracking()
            .Where(order => EF.Property<Guid>(order, "PickupWindowId") == pickupWindowId)
            .Include(order => order.Lines)
            .Include(order => order.PickupWindow)
            .OrderBy(order => order.PlacedAt).ThenBy(order => order.Id)
            .ToListAsync(cancellationToken);
        return orders.AsReadOnly();
    }
}
