using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Domain.Waitlist;
using CampusCanteen.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CampusCanteen.Api.Features.Waitlist.JoinWaitlist;

public sealed class JoinWaitlistHandler(
    CampusCanteenDbContext db,
    IStockWaitlistRepository waitlistRepository,
    TimeProvider timeProvider)
{
    public async Task<Result<bool>> HandleAsync(Guid studentId, JoinWaitlistCommand command, CancellationToken cancellationToken)
    {
        // Check if entry exists and get menu date
        var entry = await db.DailyMenus
            .SelectMany(m => m.Entries.Where(e => e.Id == command.DailyMenuEntryId)
                .Select(e => new { e.Id, m.Date, e.AvailableStock }))
            .FirstOrDefaultAsync(cancellationToken);

        if (entry is null)
            return Result<bool>.Failure(Error.NotFound("Waitlist.EntryNotFound", "Daily menu entry not found."));

        // Only allow joining waitlist if stock is 0
        if (entry.AvailableStock > 0)
            return Result<bool>.Failure(Error.Conflict("Waitlist.StockAvailable", "Cannot join waitlist when stock is available."));

        // Check if already enrolled
        var existing = await waitlistRepository.GetByStudentAndEntryAsync(studentId, command.DailyMenuEntryId, cancellationToken);
        if (existing is not null)
            return Result<bool>.Failure(Error.Conflict("Waitlist.AlreadyEnrolled", "Already enrolled in waitlist for this item."));

        var waitlistEntry = StockWaitlistEntry.Create(studentId, command.DailyMenuEntryId, entry.Date, timeProvider.GetUtcNow());
        if (waitlistEntry.IsFailure)
            return Result<bool>.Failure(waitlistEntry.Error);

        await waitlistRepository.AddAsync(waitlistEntry.Value, cancellationToken);
        return Result<bool>.Success(true);
    }
}
