using CampusCanteen.Api.Domain.Waitlist;
using CampusCanteen.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CampusCanteen.Api.Infrastructure.Repositories;

public sealed class StockWaitlistRepository(CampusCanteenDbContext db) : IStockWaitlistRepository
{
    public Task<StockWaitlistEntry?> GetByStudentAndEntryAsync(Guid studentId, Guid dailyMenuEntryId, CancellationToken cancellationToken) =>
        db.StockWaitlist
            .FirstOrDefaultAsync(e => e.StudentId == studentId && e.DailyMenuEntryId == dailyMenuEntryId, cancellationToken);

    public Task<List<StockWaitlistEntry>> GetAllForEntryAsync(Guid dailyMenuEntryId, CancellationToken cancellationToken) =>
        db.StockWaitlist
            .Where(e => e.DailyMenuEntryId == dailyMenuEntryId)
            .OrderBy(e => e.EnrolledAt)
            .ToListAsync(cancellationToken);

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
