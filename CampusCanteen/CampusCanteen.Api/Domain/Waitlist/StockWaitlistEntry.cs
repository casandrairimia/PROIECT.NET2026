using CampusCanteen.Api.Domain.Common;

namespace CampusCanteen.Api.Domain.Waitlist;

public sealed class StockWaitlistEntry
{
    public Guid Id { get; private set; }
    public Guid StudentId { get; private set; }
    public Guid DailyMenuEntryId { get; private set; }
    public DateOnly MenuDate { get; private set; }
    public DateTimeOffset EnrolledAt { get; private set; }

    private StockWaitlistEntry() { }

    public static Result<StockWaitlistEntry> Create(
        Guid studentId,
        Guid dailyMenuEntryId,
        DateOnly menuDate,
        DateTimeOffset enrolledAt)
    {
        if (studentId == Guid.Empty)
            return Result<StockWaitlistEntry>.Failure(
                Error.Validation("Waitlist.EmptyStudentId", "Student ID cannot be empty."));

        if (dailyMenuEntryId == Guid.Empty)
            return Result<StockWaitlistEntry>.Failure(
                Error.Validation("Waitlist.EmptyEntryId", "Daily menu entry ID cannot be empty."));

        if (menuDate == default)
            return Result<StockWaitlistEntry>.Failure(
                Error.Validation("Waitlist.InvalidDate", "Menu date is required."));

        return Result<StockWaitlistEntry>.Success(new StockWaitlistEntry
        {
            Id = Guid.NewGuid(),
            StudentId = studentId,
            DailyMenuEntryId = dailyMenuEntryId,
            MenuDate = menuDate,
            EnrolledAt = enrolledAt
        });
    }
}
