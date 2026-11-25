using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Domain.Notifications;

namespace CampusCanteen.Api.Features.Notifications.GetNotifications;

public sealed class GetNotificationsHandler(INotificationRepository repository)
    : IQueryHandler<GetNotificationsQuery, Result<GetNotificationsResponse>>
{
    public async Task<Result<GetNotificationsResponse>> HandleAsync(GetNotificationsQuery query, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (query.Page < 1 || query.PageSize is < 1 or > 100 || query.Page > int.MaxValue / query.PageSize)
            return Result<GetNotificationsResponse>.Failure(Error.Validation(
                "Notification.InvalidPagination", "Page must be positive and pageSize must be between 1 and 100."));

        var result = await repository.GetPageAsync(query.StudentId, query.Page, query.PageSize, cancellationToken);
        var items = result.Items.Select(notification => new NotificationResponse(
            notification.Id, notification.OrderId, notification.Status.ToString(), notification.Message,
            notification.CreatedAt, notification.ReadAt)).ToArray();
        return Result<GetNotificationsResponse>.Success(new GetNotificationsResponse(
            Array.AsReadOnly(items), result.TotalCount, result.UnreadCount, query.Page, query.PageSize));
    }
}
