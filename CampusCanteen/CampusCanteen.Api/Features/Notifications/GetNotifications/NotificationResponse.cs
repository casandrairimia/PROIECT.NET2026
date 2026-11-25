namespace CampusCanteen.Api.Features.Notifications.GetNotifications;

public sealed record NotificationResponse(Guid Id, Guid OrderId, string Status, string Message,
    DateTimeOffset CreatedAt, DateTimeOffset? ReadAt);
