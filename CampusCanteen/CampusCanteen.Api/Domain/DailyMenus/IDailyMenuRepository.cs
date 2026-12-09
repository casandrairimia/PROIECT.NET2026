using CampusCanteen.Api.Domain.Common;

namespace CampusCanteen.Api.Domain.DailyMenus;

public interface IDailyMenuRepository
{
    Task<Result<bool>> AddAsync(DailyMenu menu, CancellationToken cancellationToken = default);
    Task<DailyMenu?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<bool> ExistsOnDateAsync(DateOnly date, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<DailyMenu>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<Result<bool>> UpdateAsync(DailyMenu menu, CancellationToken cancellationToken = default);
    Task<Result<bool>> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
