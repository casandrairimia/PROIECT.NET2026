using CampusCanteen.Api.Domain.Auth;
using CampusCanteen.Api.Domain.Favorites;
using CampusCanteen.Api.Features.Notifications;
using CampusCanteen.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CampusCanteen.Api.Features.Favorites;

public sealed class FavoriteMenuEmails(CampusCanteenDbContext db, TimeZoneInfo campusZone)
{
    public async Task QueueAsync(DateTimeOffset now, CancellationToken ct)
    {
        var local = TimeZoneInfo.ConvertTime(now, campusZone);
        var today = DateOnly.FromDateTime(local.DateTime);
        var time = TimeOnly.FromDateTime(local.DateTime);
        if (time < new TimeOnly(7, 0))
            return;

        var matches = await (
            from menu in db.DailyMenus
            where menu.Date == today && menu.IsPublished && menu.OrderCutoff > time
            from entry in menu.Entries
            where entry.AvailableStock > 0
            join favorite in db.StudentFavorites on entry.MenuItemId equals favorite.MenuItemId
            join item in db.MenuItems on favorite.MenuItemId equals item.Id
            join account in db.StudentAccounts on favorite.StudentId equals account.Id
            where account.Role == UserRole.Student && account.EmailVerifiedAt != null
            where !db.StudentProfiles.Any(p => p.StudentId == account.Id && !p.OrderNotifications)
            where !db.FavoriteMenuAlerts.Any(a => a.MenuDate == today &&
                a.StudentId == account.Id && a.MenuItemId == item.Id)
            select new { account.Email, StudentId = account.Id, item.Id, item.Title, menu.OrderCutoff }
        ).ToListAsync(ct);

        if (matches.Count == 0)
            return;

        foreach (var group in matches.GroupBy(m => new { m.StudentId, m.Email }))
        {
            var dishes = group.DistinctBy(m => m.Id).OrderBy(m => m.Title).ToArray();
            var cutoff = group.Min(m => m.OrderCutoff);
            var expires = TimeZoneInfo.ConvertTimeToUtc(today.ToDateTime(cutoff), campusZone);
            var names = string.Join("\n", dishes.Select(m => $"• {m.Title}"));
            db.FavoriteMenuAlerts.AddRange(dishes.Select(m =>
                new FavoriteMenuAlert(today, group.Key.StudentId, m.Id)));
            db.EmailDeliveries.Add(new EmailDelivery
            {
                NotificationId = Guid.NewGuid(),
                To = group.Key.Email,
                Subject = "CampusCanteen | Favoritele tale în meniul de azi",
                Body = $"Astăzi, {today:dd.MM.yyyy}, găsești în meniu:\n{names}\n\n" +
                       $"Poți comanda în CampusCanteen înainte de ora {cutoff:HH:mm}, în limita stocului disponibil.",
                DueAt = now.ToUnixTimeSeconds(),
                ExpiresAt = new DateTimeOffset(expires).ToUnixTimeSeconds()
            });
        }

        // A concurrent duplicate rolls back both the alert markers and the queued emails.
        await db.SaveChangesAsync(ct);
    }
}
