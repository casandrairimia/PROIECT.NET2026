namespace CampusCanteen.Api.Features.Notifications.MarkNotificationRead;

public sealed record MarkNotificationReadCommand(Guid StudentId, Guid Id);
