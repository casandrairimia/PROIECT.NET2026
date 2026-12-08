using CampusCanteen.Api.Domain.Auth;
using CampusCanteen.Api.Domain.Notifications;
using CampusCanteen.Api.Domain.Orders;
using CampusCanteen.Api.Features.Notifications;
using Microsoft.EntityFrameworkCore;

namespace CampusCanteen.Api.Infrastructure.Persistence;

internal static class EmailDeliveryWriter
{
    public static async Task StageAsync(CampusCanteenDbContext db, DateTimeOffset now, CancellationToken ct)
    {
        var notifications = db.ChangeTracker.Entries<OrderNotification>()
            .Where(entry => entry.State == EntityState.Added)
            .Select(entry => entry.Entity)
            .ToArray();
        if (notifications.Length == 0)
            return;

        var studentIds = notifications.Select(notification => notification.StudentId).Distinct().ToArray();
        var recipients = await db.StudentAccounts.AsNoTracking()
            .Where(account => studentIds.Contains(account.Id) &&
                account.Role == UserRole.Student && account.EmailVerifiedAt != null)
            .ToDictionaryAsync(account => account.Id, account => account.Email, ct);
        var orders = db.ChangeTracker.Entries<Order>()
            .Select(entry => entry.Entity)
            .ToDictionary(order => order.Id);
        var staged = db.EmailDeliveries.Local.Select(delivery => delivery.NotificationId).ToHashSet();
        foreach (var notification in notifications)
        {
            if (!recipients.TryGetValue(notification.StudentId, out var email) ||
                !staged.Add(notification.Id))
                continue;

            if (!orders.TryGetValue(notification.OrderId, out var order))
                throw new InvalidOperationException($"Order {notification.OrderId} must be tracked when its notification is saved.");

            var content = OrderNotificationEmailContent.Create(notification, order);
            db.EmailDeliveries.Add(new EmailDelivery
            {
                NotificationId = notification.Id,
                To = email,
                Subject = content.Subject,
                Body = content.Body,
                DueAt = now.ToUnixTimeSeconds(),
                ExpiresAt = now.AddHours(24).ToUnixTimeSeconds()
            });
        }
    }
}
