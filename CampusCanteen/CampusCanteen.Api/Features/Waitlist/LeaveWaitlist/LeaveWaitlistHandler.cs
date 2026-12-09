using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Domain.Waitlist;

namespace CampusCanteen.Api.Features.Waitlist.LeaveWaitlist;

public sealed class LeaveWaitlistHandler(IStockWaitlistRepository waitlistRepository)
{
    public async Task<Result<bool>> HandleAsync(Guid studentId, LeaveWaitlistCommand command, CancellationToken cancellationToken)
    {
        var entry = await waitlistRepository.GetByStudentAndEntryAsync(studentId, command.DailyMenuEntryId, cancellationToken);
        if (entry is null)
            return Result<bool>.Failure(Error.NotFound("Waitlist.NotEnrolled", "Not enrolled in waitlist for this item."));

        await waitlistRepository.RemoveAsync(entry, cancellationToken);
        return Result<bool>.Success(true);
    }
}
