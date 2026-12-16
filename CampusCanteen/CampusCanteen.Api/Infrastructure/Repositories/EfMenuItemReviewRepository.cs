using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Domain.DailyMenus;
using CampusCanteen.Api.Domain.Orders;
using CampusCanteen.Api.Domain.Reviews;
using CampusCanteen.Api.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace CampusCanteen.Api.Infrastructure.Repositories;

public sealed class EfMenuItemReviewRepository(CampusCanteenDbContext db) : IMenuItemReviewRepository
{
    private const int SqliteUniqueConstraint = 2067;

    public Task<bool> ExistsAsync(
        Guid studentId, Guid menuItemId, CancellationToken cancellationToken = default) =>
        db.MenuItemReviews.AnyAsync(
            review => review.StudentId == studentId && review.MenuItemId == menuItemId, cancellationToken);

    public Task<bool> HasPickedUpMenuItemAsync(
        Guid studentId, Guid menuItemId, CancellationToken cancellationToken = default) =>
        db.Orders
            .Where(order => order.StudentId == studentId && order.Status == OrderStatus.PickedUp)
            .SelectMany(order => order.Lines)
            .Join(db.Set<DailyMenuEntry>(), line => line.DailyMenuEntryId, entry => entry.Id,
                (line, entry) => entry.MenuItemId)
            .AnyAsync(id => id == menuItemId, cancellationToken);

    public async Task<MenuItemReviewPage> GetPageAsync(
        Guid menuItemId, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var query = db.MenuItemReviews.AsNoTracking().Where(review => review.MenuItemId == menuItemId);
        var totalCount = await query.CountAsync(cancellationToken);
        var averageRating = await query.AverageAsync(review => (double?)review.Rating, cancellationToken);
        var items = await query.OrderByDescending(review => review.CreatedAt)
            .ThenByDescending(review => review.Id)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        return new MenuItemReviewPage(items.AsReadOnly(), totalCount, averageRating);
    }

    public async Task<IReadOnlyList<MenuItemReview>> GetByStudentAsync(
        Guid studentId, CancellationToken cancellationToken = default) =>
        await db.MenuItemReviews.AsNoTracking()
            .Where(review => review.StudentId == studentId)
            .OrderByDescending(review => review.CreatedAt)
            .ThenByDescending(review => review.Id)
            .ToListAsync(cancellationToken);

    public async Task<Result<bool>> AddAsync(MenuItemReview review, CancellationToken cancellationToken = default)
    {
        db.MenuItemReviews.Add(review);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return Result<bool>.Success(true);
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is SqliteException { SqliteExtendedErrorCode: SqliteUniqueConstraint }
            && exception.Entries.Any(entry => ReferenceEquals(entry.Entity, review)))
        {
            // A concurrent request saved the same student's review after the handler's check.
            db.Entry(review).State = EntityState.Detached;
            return Result<bool>.Failure(MenuItemReview.AlreadyReviewed);
        }
    }
}
