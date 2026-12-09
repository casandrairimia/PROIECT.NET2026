using Microsoft.EntityFrameworkCore;

namespace CampusCanteen.Api.Features.Notifications;

[Index(nameof(DueAt), nameof(Id))]
[Index(nameof(NotificationId), IsUnique = true)]
public sealed class EmailDelivery
{
    public long Id { get; set; }
    public Guid NotificationId { get; set; }
    public required string To { get; set; }
    public required string Subject { get; set; }
    public required string Body { get; set; }
    public long DueAt { get; set; }
    public long ExpiresAt { get; set; }
    public int Attempts { get; set; }
}
