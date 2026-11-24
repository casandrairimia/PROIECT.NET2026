namespace CampusCanteen.Api.Common.Calendar;

public enum AcademicPeriodType
{
    Unknown,
    Teaching,
    Exams,
    Retakes,
    Vacation
}

public sealed record AcademicPeriod(
    DateOnly From,
    DateOnly To,
    AcademicPeriodType Type
);

public sealed class AcademicCalendar
{
    private static readonly AcademicPeriod[] Periods =
    [
        // Academic year 2025-2026

        new(new(2025, 9, 29), new(2025, 12, 21),
            AcademicPeriodType.Teaching),

        new(new(2025, 12, 22), new(2026, 1, 4),
            AcademicPeriodType.Vacation),

        new(new(2026, 1, 5), new(2026, 1, 18),
            AcademicPeriodType.Teaching),

        new(new(2026, 1, 19), new(2026, 2, 8),
            AcademicPeriodType.Exams),

        new(new(2026, 2, 9), new(2026, 2, 15),
            AcademicPeriodType.Retakes),

        new(new(2026, 2, 16), new(2026, 4, 12),
            AcademicPeriodType.Teaching),

        new(new(2026, 4, 13), new(2026, 4, 19),
            AcademicPeriodType.Vacation),

        new(new(2026, 4, 20), new(2026, 5, 31),
            AcademicPeriodType.Teaching),

        new(new(2026, 6, 1), new(2026, 6, 21),
            AcademicPeriodType.Exams),

        new(new(2026, 6, 22), new(2026, 6, 28),
            AcademicPeriodType.Retakes),

        new(new(2026, 6, 29), new(2026, 9, 27),
            AcademicPeriodType.Vacation),

        // Academic year 2026-2027

        new(new(2026, 9, 28), new(2026, 12, 20),
            AcademicPeriodType.Teaching),

        new(new(2026, 12, 21), new(2027, 1, 3),
            AcademicPeriodType.Vacation),

        new(new(2027, 1, 4), new(2027, 1, 17),
            AcademicPeriodType.Teaching),

        new(new(2027, 1, 18), new(2027, 2, 7),
            AcademicPeriodType.Exams),

        new(new(2027, 2, 8), new(2027, 2, 14),
            AcademicPeriodType.Retakes),

        new(new(2027, 2, 15), new(2027, 5, 2),
            AcademicPeriodType.Teaching),

        new(new(2027, 5, 3), new(2027, 5, 9),
            AcademicPeriodType.Vacation),

        new(new(2027, 5, 10), new(2027, 5, 30),
            AcademicPeriodType.Teaching),

        new(new(2027, 5, 31), new(2027, 6, 20),
            AcademicPeriodType.Exams),

        new(new(2027, 6, 21), new(2027, 6, 27),
            AcademicPeriodType.Retakes),

        new(new(2027, 6, 28), new(2027, 9, 26),
            AcademicPeriodType.Vacation)
    ];

    private readonly HashSet<DateOnly> _additionalClosures;

    public AcademicCalendar(
        IEnumerable<DateOnly>? additionalClosures = null)
    {
        _additionalClosures = additionalClosures is null
            ? []
            : new HashSet<DateOnly>(additionalClosures);
    }

    public AcademicPeriodType GetPeriod(DateOnly date)
    {
        return Periods.FirstOrDefault(period =>
            date >= period.From &&
            date <= period.To)?.Type
            ?? AcademicPeriodType.Unknown;
    }

    public bool IsOperatingDay(DateOnly date)
    {
        if (date.DayOfWeek is
            DayOfWeek.Saturday or DayOfWeek.Sunday)
        {
            return false;
        }

        if (_additionalClosures.Contains(date))
        {
            return false;
        }

        return GetPeriod(date) is
            AcademicPeriodType.Teaching or
            AcademicPeriodType.Exams or
            AcademicPeriodType.Retakes;
    }

    public IReadOnlyList<DateOnly> GetPreviousOperatingDays(
        DateOnly lastDate,
        int count)
    {
        if (count <= 0)
            throw new ArgumentOutOfRangeException(nameof(count));

        var result = new List<DateOnly>();

        var earliest = Periods[0].From;

        for (var date = lastDate;
             date >= earliest;
             date = date.AddDays(-1))
        {
            if (IsOperatingDay(date))
                result.Add(date);

            if (result.Count == count)
                break;
        }

        if (result.Count != count)
        {
            throw new InvalidOperationException(
                "Not enough operating days in the configured calendar.");
        }

        result.Reverse();
        return result;
    }

    public IReadOnlyList<DateOnly> GetNextOperatingDays(
        DateOnly afterDate,
        int count)
    {
        if (count <= 0)
            throw new ArgumentOutOfRangeException(nameof(count));

        var result = new List<DateOnly>();
        var latest = Periods[^1].To;

        for (var date = afterDate.AddDays(1);
             date <= latest;
             date = date.AddDays(1))
        {
            if (IsOperatingDay(date))
                result.Add(date);

            if (result.Count == count)
                break;
        }

        if (result.Count != count)
        {
            throw new InvalidOperationException(
                "Not enough future operating days in the calendar.");
        }

        return result;
    }
}