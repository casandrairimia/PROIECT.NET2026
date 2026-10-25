using CampusCanteen.Api.Domain.Common;

namespace CampusCanteen.Api.Domain.MenuItems;

public interface IMenuItemRepository
{
    Task<Result<bool>> AddAsync(MenuItem item, CancellationToken cancellationToken = default);
    Task<MenuItem?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<MenuItem>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<Result<bool>> UpdateAsync(MenuItem item, CancellationToken cancellationToken = default);
    Task<Result<bool>> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
