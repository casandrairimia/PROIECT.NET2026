namespace CampusCanteen.Api.Domain.Notifications;

public sealed record NotificationPage(IReadOnlyList<OrderNotification> Items, int TotalCount, int UnreadCount);
