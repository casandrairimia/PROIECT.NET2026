using CampusCanteen.Api.Domain.Common;

namespace CampusCanteen.Api.Domain.Notifications;

public interface INotificationRepository
{
    Task<NotificationPage> GetPageAsync(Guid studentId, int page, int pageSize, CancellationToken cancellationToken = default);
    Task<Result<bool>> MarkReadAsync(Guid studentId, Guid notificationId, DateTimeOffset now, CancellationToken cancellationToken = default);
}
