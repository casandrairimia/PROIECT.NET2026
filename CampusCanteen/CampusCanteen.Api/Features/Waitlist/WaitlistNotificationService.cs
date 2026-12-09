using CampusCanteen.Api.Domain.Auth;
using CampusCanteen.Api.Domain.Waitlist;
using CampusCanteen.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CampusCanteen.Api.Features.Waitlist;

public class WaitlistNotificationService(
    CampusCanteenDbContext db,
    IStockWaitlistRepository waitlistRepository,
    IEmailSender emailSender)
{
    public virtual async Task NotifyStockAvailableAsync(Guid dailyMenuEntryId, CancellationToken cancellationToken)
    {
        // Get dish name and all waiting students
        var dishInfo = await db.DailyMenus
            .SelectMany(m => m.Entries)
            .Where(e => e.Id == dailyMenuEntryId)
            .Join(db.MenuItems, e => e.MenuItemId, mi => mi.Id, (e, mi) => new { DishName = mi.Title })
            .FirstOrDefaultAsync(cancellationToken);

        if (dishInfo is null)
            return;

        var waitingStudents = await waitlistRepository.GetAllForEntryAsync(dailyMenuEntryId, cancellationToken);
        if (waitingStudents.Count == 0)
            return;

        // Get student emails
        var studentIds = waitingStudents.Select(w => w.StudentId).ToList();
        var studentEmails = await db.StudentAccounts
            .Where(s => studentIds.Contains(s.Id))
            .Select(s => new { s.Id, s.Email })
            .ToListAsync(cancellationToken);

        var emailMap = studentEmails.ToDictionary(s => s.Id, s => s.Email);

        // Send emails to all waiting students
        var emailTasks = waitingStudents
            .Where(w => emailMap.ContainsKey(w.StudentId))
            .Select(w => emailSender.SendAsync(
                emailMap[w.StudentId],
                "Preparat disponibil - CampusCanteen",
                $"Preparatul \"{dishInfo.DishName}\" este din nou disponibil! Comanda acum înainte să se epuizeze stocul.",
                cancellationToken));

        await Task.WhenAll(emailTasks);
    }
}
