using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Domain.Reviews;

namespace CampusCanteen.Api.Tests.Fakes;

public sealed class FakeMenuItemReviewRepository(params MenuItemReview[] reviews) : IMenuItemReviewRepository
{
    private readonly List<MenuItemReview> _reviews = [.. reviews];

    public HashSet<(Guid StudentId, Guid MenuItemId)> PickedUp { get; } = [];
    public Error? AddFailure { get; init; }
    public IReadOnlyList<MenuItemReview> Reviews => _reviews;

    public Task<bool> ExistsAsync(Guid studentId, Guid menuItemId, CancellationToken cancellationToken = default) =>
        Task.FromResult(_reviews.Any(review => review.StudentId == studentId && review.MenuItemId == menuItemId));

    public Task<bool> HasPickedUpMenuItemAsync(
        Guid studentId, Guid menuItemId, CancellationToken cancellationToken = default) =>
        Task.FromResult(PickedUp.Contains((studentId, menuItemId)));

    public Task<MenuItemReviewPage> GetPageAsync(
        Guid menuItemId, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var matches = _reviews.Where(review => review.MenuItemId == menuItemId)
            .OrderByDescending(review => review.CreatedAt).ToArray();
        return Task.FromResult(new MenuItemReviewPage(
            matches.Skip((page - 1) * pageSize).Take(pageSize).ToArray(),
            matches.Length,
            matches.Average(review => (double?)review.Rating)));
    }

    public Task<IReadOnlyList<MenuItemReview>> GetByStudentAsync(
        Guid studentId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<MenuItemReview>>(
            _reviews.Where(review => review.StudentId == studentId).ToArray());

    public Task<Result<bool>> AddAsync(MenuItemReview review, CancellationToken cancellationToken = default)
    {
        if (AddFailure is not null)
            return Task.FromResult(Result<bool>.Failure(AddFailure));

        _reviews.Add(review);
        return Task.FromResult(Result<bool>.Success(true));
    }
}
