using CampusCanteen.Api.Domain.Common;

namespace CampusCanteen.Api.Domain.Orders;

public interface IPickupWindowRepository
{
    Task<Result<bool>> AddAsync(PickupWindow window, CancellationToken cancellationToken = default);
    Task<PickupWindow?> GetByStartAsync(DateTimeOffset startsAt, CancellationToken cancellationToken = default);
    // Matches the date of StartsAt in the offset the window was configured with.
    Task<IReadOnlyList<PickupWindow>> GetByDateAsync(DateOnly date, CancellationToken cancellationToken = default);
    Task<Result<bool>> UpdateAsync(PickupWindow window, CancellationToken cancellationToken = default);
}
