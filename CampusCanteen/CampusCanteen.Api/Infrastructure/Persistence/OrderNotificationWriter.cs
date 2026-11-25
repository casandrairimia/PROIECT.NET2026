using CampusCanteen.Api.Domain.Notifications;
using CampusCanteen.Api.Domain.Orders;
using Microsoft.EntityFrameworkCore;

namespace CampusCanteen.Api.Infrastructure.Persistence;

internal static class OrderNotificationWriter
{
    public static async Task StageAsync(CampusCanteenDbContext db, DateTimeOffset now, CancellationToken cancellationToken)
    {
        db.ChangeTracker.DetectChanges();
        var changedOrders = db.ChangeTracker.Entries<Order>()
            .Where(entry => entry.State == EntityState.Added ||
                (entry.State == EntityState.Modified && entry.Property(order => order.Status).IsModified &&
                 entry.Property(order => order.Status).OriginalValue != entry.Entity.Status))
            .Select(entry => entry.Entity).ToArray();
        if (changedOrders.Length == 0)
            return;

        var studentIds = changedOrders.Select(order => order.StudentId).Distinct().ToArray();
        var preferences = await db.StudentProfiles.AsNoTracking()
            .Where(profile => studentIds.Contains(profile.StudentId))
            .ToDictionaryAsync(profile => profile.StudentId, profile => profile.OrderNotifications, cancellationToken);
        var staged = db.ChangeTracker.Entries<OrderNotification>()
            .Select(entry => (entry.Entity.OrderId, entry.Entity.OrderVersion)).ToHashSet();
        foreach (var order in changedOrders)
        {
            if (preferences.GetValueOrDefault(order.StudentId, true) && staged.Add((order.Id, order.Version)))
                db.OrderNotifications.Add(OrderNotification.ForOrder(order, now));
        }
    }
}
