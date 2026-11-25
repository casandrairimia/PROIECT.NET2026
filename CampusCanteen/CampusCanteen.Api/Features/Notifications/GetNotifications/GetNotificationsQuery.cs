namespace CampusCanteen.Api.Features.Notifications.GetNotifications;

public sealed record GetNotificationsQuery(Guid StudentId, int Page = 1, int PageSize = 20);
