using CampusCanteen.Api.Domain.Common;

namespace CampusCanteen.Api.Domain.Reviews;

public interface IMenuItemReviewRepository
{
    Task<bool> ExistsAsync(Guid studentId, Guid menuItemId, CancellationToken cancellationToken = default);

    // True when the student has a picked-up order containing the dish.
    Task<bool> HasPickedUpMenuItemAsync(Guid studentId, Guid menuItemId, CancellationToken cancellationToken = default);

    Task<MenuItemReviewPage> GetPageAsync(Guid menuItemId, int page, int pageSize, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<MenuItemReview>> GetByStudentAsync(Guid studentId, CancellationToken cancellationToken = default);

    // Returns a conflict when the student already reviewed the dish, including after a concurrent insert.
    Task<Result<bool>> AddAsync(MenuItemReview review, CancellationToken cancellationToken = default);
}
