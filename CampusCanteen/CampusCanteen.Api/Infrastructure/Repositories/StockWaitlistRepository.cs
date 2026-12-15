using CampusCanteen.Api.Domain.Waitlist;
using CampusCanteen.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CampusCanteen.Api.Infrastructure.Repositories;

public sealed class StockWaitlistRepository(CampusCanteenDbContext db) : IStockWaitlistRepository
{
    public Task<StockWaitlistEntry?> GetByStudentAndEntryAsync(Guid studentId, Guid dailyMenuEntryId, CancellationToken cancellationToken) =>
        db.StockWaitlist
            .FirstOrDefaultAsync(e => e.StudentId == studentId && e.DailyMenuEntryId == dailyMenuEntryId, cancellationToken);

    public async Task<List<StockWaitlistEntry>> GetAllForStudentAsync(Guid studentId, CancellationToken cancellationToken)
    {
        var entries = await db.StockWaitlist
            .Where(e => e.StudentId == studentId)
            .ToListAsync(cancellationToken);

        // SQLite cannot sort DateTimeOffset through EF Core; sort after loading this student's entries.
        return entries
            .OrderBy(e => e.MenuDate)
            .ThenBy(e => e.EnrolledAt)
            .ThenBy(e => e.Id)
            .ToList();
    }

    public async Task<List<StockWaitlistEntry>> GetAllForEntryAsync(Guid dailyMenuEntryId, CancellationToken cancellationToken)
    {
        var entries = await db.StockWaitlist
            .Where(e => e.DailyMenuEntryId == dailyMenuEntryId)
            .ToListAsync(cancellationToken);

        // SQLite cannot sort DateTimeOffset; compare actual instants after loading this entry's queue.
        return entries.OrderBy(e => e.EnrolledAt).ThenBy(e => e.Id).ToList();
    }

    public async Task AddAsync(StockWaitlistEntry entry, CancellationToken cancellationToken)
    {
        await db.StockWaitlist.AddAsync(entry, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task RemoveAsync(StockWaitlistEntry entry, CancellationToken cancellationToken)
    {
        db.StockWaitlist.Remove(entry);
        await db.SaveChangesAsync(cancellationToken);
    }

    public Task<int> CountForEntryAsync(Guid dailyMenuEntryId, CancellationToken cancellationToken) =>
        db.StockWaitlist.CountAsync(e => e.DailyMenuEntryId == dailyMenuEntryId, cancellationToken);
}
