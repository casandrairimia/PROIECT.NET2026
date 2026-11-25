namespace CampusCanteen.Api.Features.Notifications.GetNotifications;

public sealed record GetNotificationsResponse(IReadOnlyList<NotificationResponse> Items,
    int TotalCount, int UnreadCount, int Page, int PageSize);
