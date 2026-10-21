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
    public void UpdateMenu(
        DateOnly date,
        TimeOnly orderCutoff,
        IReadOnlyCollection<(Guid MenuItemId, int InitialStock)> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);

        if (IsPublished && date != Date)
            throw new InvalidOperationException("Cannot change the date of a published menu.");

        if (entries.Any(e => e.MenuItemId == Guid.Empty))
            throw new ArgumentException("MenuItem ID cannot be empty.");

        if (entries.Any(e => e.InitialStock < 0))
            throw new ArgumentOutOfRangeException(nameof(entries), "Stock cannot be negative.");

        if (entries.Select(e => e.MenuItemId).Distinct().Count() != entries.Count)
            throw new InvalidOperationException("The same menu item appears more than once.");

        if (IsPublished && entries.Count == 0)
            throw new InvalidOperationException("A published menu must have at least one entry.");

        var desired = entries.ToDictionary(e => e.MenuItemId, e => e.InitialStock);

        foreach (var existing in _entries)
        {
            if (!desired.TryGetValue(existing.MenuItemId, out int newStock))
            {
                if (existing.ReservedCount > 0)
                    throw new InvalidOperationException(
                        "Cannot remove a menu item that already has reserved portions.");
            }
            else if (newStock < existing.ReservedCount)
            {
                throw new InvalidOperationException(
                    "Stock cannot be lower than the portions already reserved.");
            }
        }

        Date = date;
        OrderCutoff = orderCutoff;

        _entries.RemoveAll(e => !desired.ContainsKey(e.MenuItemId));

        foreach (var (menuItemId, stock) in desired)
        {
            var existing = _entries.FirstOrDefault(e => e.MenuItemId == menuItemId);

            if (existing is null)
                _entries.Add(new DailyMenuEntry(Guid.NewGuid(), menuItemId, stock));
            else
                existing.ChangeInitialStock(stock);
        }
    }
}