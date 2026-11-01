using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Domain.DailyMenus;

namespace CampusCanteen.Api.Domain.Orders;

public interface IOrderPlacementRepository
{
    // Menu and window must be loaded by repositories sharing the same unit of work.
    Task<Result<bool>> SaveAsync(
        Order order,
        DailyMenu menu,
        PickupWindow pickupWindow,
        CancellationToken cancellationToken = default);

    // Abandons unsaved reservations when any step of placement fails.
    void DiscardChanges();
}
