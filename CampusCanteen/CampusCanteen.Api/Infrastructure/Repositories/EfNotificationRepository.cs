using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Domain.Notifications;
using CampusCanteen.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CampusCanteen.Api.Infrastructure.Repositories;

public sealed class EfNotificationRepository(CampusCanteenDbContext db) : INotificationRepository
{
    public async Task<NotificationPage> GetPageAsync(
        Guid studentId, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var query = db.OrderNotifications.AsNoTracking().Where(notification => notification.StudentId == studentId);
        var totalCount = await query.CountAsync(cancellationToken);
        var unreadCount = await query.CountAsync(notification => notification.ReadAt == null, cancellationToken);
        var items = await query.OrderByDescending(notification => notification.CreatedAt)
            .ThenByDescending(notification => notification.Id)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        return new NotificationPage(items.AsReadOnly(), totalCount, unreadCount);
    }

    public async Task<Result<bool>> MarkReadAsync(
        Guid studentId, Guid notificationId, DateTimeOffset now, CancellationToken cancellationToken = default)
    {
        // One conditional update preserves the first read time even when requests are repeated or concurrent.
        var affected = await db.OrderNotifications
            .Where(notification => notification.Id == notificationId && notification.StudentId == studentId)
            .ExecuteUpdateAsync(update => update.SetProperty(notification => notification.ReadAt,
                notification => notification.ReadAt ?? now), cancellationToken);
        return affected == 0
            ? Result<bool>.Failure(Error.NotFound("Notification.NotFound", "Notification not found."))
            : Result<bool>.Success(true);
    }
}
