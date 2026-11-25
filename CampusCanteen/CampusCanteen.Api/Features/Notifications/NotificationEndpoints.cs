using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Features.Notifications.GetNotifications;
using CampusCanteen.Api.Features.Notifications.MarkNotificationRead;

namespace CampusCanteen.Api.Features.Notifications;

public static class NotificationEndpoints
{
    public static void MapNotificationEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/v1/student/notifications").WithTags("Notifications").RequireStudent();
        GetNotificationsEndpoint.Map(group);
        MarkNotificationReadEndpoint.Map(group);
    }
}
