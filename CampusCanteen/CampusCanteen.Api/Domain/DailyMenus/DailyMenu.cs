namespace CampusCanteen.Api.Domain.DailyMenus;

public class DailyMenu
{
    private readonly List<DailyMenuEntry> _entries = new();

    public Guid Id { get; private set; }
    public DateOnly Date { get; private set; }
    public bool IsPublished { get; private set; }
    public TimeOnly OrderCutoff { get; private set; }

    public IReadOnlyList<DailyMenuEntry> Entries => _entries.AsReadOnly();

    public DailyMenu(Guid id, DateOnly date, TimeOnly orderCutoff)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException("Daily menu ID cannot be empty.");
        }

        if (date == default)
        {
            throw new ArgumentException("A valid date is required.", nameof(date));
        }

        Id = id;
        Date = date;
        OrderCutoff = orderCutoff;
        IsPublished = false;
    }

    public void AddEntry(DailyMenuEntry entry)
    {
        if (entry == null)
        {
            throw new ArgumentNullException(nameof(entry));
        }

        if (_entries.Any(e => e.MenuItemId == entry.MenuItemId))
        {
            throw new InvalidOperationException("This menu item already exists in the daily menu.");
        }

        _entries.Add(entry);
    }
    
    public bool AcceptsOrders(DateTimeOffset now)
    {
        if (!IsPublished)
        {
            return false;
        }

        DateOnly currentDate = DateOnly.FromDateTime(now.DateTime);

        if (currentDate != Date)
        {
            return false;
        }

        TimeOnly currentTime = TimeOnly.FromDateTime(now.DateTime);

        return currentTime < OrderCutoff;
    }
    
    public void Publish()
    {
        if (IsPublished)
        {
            throw new InvalidOperationException("Daily menu is already published.");
        }

        if (_entries.Count == 0)
        {
            throw new InvalidOperationException("Cannot publish a daily menu without entries.");
        }

        IsPublished = true;
    }
    
    public void ReservePortions(Guid entryId, int qty)
    {
        if (!IsPublished)
        {
            throw new InvalidOperationException("Cannot reserve portions from an unpublished menu.");
        }

        DailyMenuEntry? entry = _entries.FirstOrDefault(e => e.Id == entryId);

        if (entry == null)
        {
            throw new InvalidOperationException("Entry not found in the daily menu.");
        }

        entry.Reserve(qty);
    }
    
    public void ReleasePortions(Guid entryId, int qty)
    {
        DailyMenuEntry? entry = _entries.FirstOrDefault(e => e.Id == entryId);

        if (entry == null)
        {
            throw new InvalidOperationException("Entry not found in the daily menu.");
        }

        entry.Release(qty);
    }
}