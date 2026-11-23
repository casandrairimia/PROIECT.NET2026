using CampusCanteen.Api.Domain.Common;

namespace CampusCanteen.Api.Domain.DailyMenus;

public class DailyMenu
{
    private readonly List<DailyMenuEntry> _entries = new();

    public Guid Id { get; private set; }
    public DateOnly Date { get; private set; }
    public bool IsPublished { get; private set; }
    public TimeOnly OrderCutoff { get; private set; }

    public IReadOnlyList<DailyMenuEntry> Entries => _entries.AsReadOnly();

    public Result<DailyMenuEntry> GetEntry(Guid entryId)
    {
        var entry = _entries.FirstOrDefault(entry => entry.Id == entryId);
        return entry is null
            ? Result<DailyMenuEntry>.Failure(
                Error.NotFound("DailyMenu.EntryNotFound", "Entry not found in the daily menu."))
            : Result<DailyMenuEntry>.Success(entry);
    }

    public static Result<DailyMenu> Create(DateOnly date, TimeOnly orderCutoff)
    {
        if (date == default)
        {
            return Result<DailyMenu>.Failure(Error.Validation("DailyMenu.InvalidDate", "A valid date is required."));
        }

        return Result<DailyMenu>.Success(new DailyMenu(Guid.NewGuid(), date, orderCutoff, false));
    }

    // Single constructor; EF Core also binds it to restore persisted state.
    private DailyMenu(Guid id, DateOnly date, TimeOnly orderCutoff, bool isPublished)
    {
        Id = id;
        Date = date;
        OrderCutoff = orderCutoff;
        IsPublished = isPublished;
    }
    
    public Result<bool> AddEntry(DailyMenuEntry entry)
    {
        if (entry == null)
        {
            return Result<bool>.Failure(Error.Validation("DailyMenu.NullEntry", "Entry is required."));
        }

        if (_entries.Any(e => e.MenuItemId == entry.MenuItemId))
        {
            return Result<bool>.Failure(Error.Conflict("DailyMenu.DuplicateItem", "This menu item already exists in the daily menu."));
        }

        _entries.Add(entry);
        return Result<bool>.Success(true);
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
    
    public Result<bool> Publish()
    {
        if (IsPublished)
        {
            return Result<bool>.Failure(Error.Conflict("DailyMenu.AlreadyPublished", "Daily menu is already published."));
        }

        if (_entries.Count == 0)
        {
            return Result<bool>.Failure(Error.Conflict("DailyMenu.NoEntries", "Cannot publish a daily menu without entries."));
        }

        IsPublished = true;
        return Result<bool>.Success(true);
    }
    
    public Result<bool> ReservePortions(Guid entryId, int qty)
    {
        if (!IsPublished)
        {
            return Result<bool>.Failure(Error.Conflict("DailyMenu.Unpublished", "Cannot reserve portions from an unpublished menu."));
        }

        DailyMenuEntry? entry = _entries.FirstOrDefault(e => e.Id == entryId);

        if (entry == null)
        {
            return Result<bool>.Failure(Error.NotFound("DailyMenu.EntryNotFound", "Entry not found in the daily menu."));
        }

        return entry.Reserve(qty);
    }
    
    public Result<bool> ReleasePortions(Guid entryId, int qty)
    {
        DailyMenuEntry? entry = _entries.FirstOrDefault(e => e.Id == entryId);

        if (entry == null)
        {
            return Result<bool>.Failure(Error.NotFound("DailyMenu.EntryNotFound", "Entry not found in the daily menu."));
        }

        return entry.Release(qty);
    }
    public Result<bool> UpdateMenu(
        DateOnly date,
        TimeOnly orderCutoff,
        IReadOnlyCollection<(Guid MenuItemId, int InitialStock)> entries)
    {
        if (entries is null)
            return Result<bool>.Failure(Error.Validation("DailyMenu.NullEntries", "entries is required."));

        if (date == default)
            return Result<bool>.Failure(Error.Validation("DailyMenu.InvalidDate", "A valid date is required."));

        if (IsPublished && date != Date)
            return Result<bool>.Failure(Error.Conflict("DailyMenu.PublishedDateChange", "Cannot change the date of a published menu."));

        if (entries.Any(e => e.MenuItemId == Guid.Empty))
            return Result<bool>.Failure(Error.Validation("DailyMenu.EmptyMenuItemId", "MenuItem ID cannot be empty."));

        if (entries.Any(e => e.InitialStock < 0))
            return Result<bool>.Failure(Error.Validation("DailyMenu.NegativeStock", "Stock cannot be negative."));

        if (entries.Select(e => e.MenuItemId).Distinct().Count() != entries.Count)
            return Result<bool>.Failure(Error.Conflict("DailyMenu.DuplicateItem", "The same menu item appears more than once."));

        if (IsPublished && entries.Count == 0)
            return Result<bool>.Failure(Error.Conflict("DailyMenu.NoEntries", "A published menu must have at least one entry."));

        var desired = entries.ToDictionary(e => e.MenuItemId, e => e.InitialStock);

        foreach (var existing in _entries)
        {
            if (!desired.TryGetValue(existing.MenuItemId, out int newStock))
            {
                if (existing.ReservedCount > 0)
                    return Result<bool>.Failure(Error.Conflict("DailyMenu.ReservedEntryRemoval", "Cannot remove a menu item that already has reserved portions."));
            }
            else if (newStock < existing.ReservedCount)
            {
                return Result<bool>.Failure(Error.Conflict("DailyMenu.StockBelowReserved", "Stock cannot be lower than the portions already reserved."));
            }
        }

        var additions = new List<DailyMenuEntry>();
        foreach (var (menuItemId, stock) in desired)
        {
            var existing = _entries.FirstOrDefault(e => e.MenuItemId == menuItemId);
            if (existing is null)
            {
                var created = DailyMenuEntry.Create(menuItemId, stock);
                if (created.IsFailure)
                    return Result<bool>.Failure(created.Error);
                additions.Add(created.Value);
            }
        }

        // All requested stocks and removals have been validated before changing state.
        foreach (var existing in _entries.Where(e => desired.ContainsKey(e.MenuItemId)))
        {
            var changed = existing.ChangeInitialStock(desired[existing.MenuItemId]);
            if (changed.IsFailure)
                return changed;
        }

        _entries.RemoveAll(e => !desired.ContainsKey(e.MenuItemId));
        _entries.AddRange(additions);
        Date = date;
        OrderCutoff = orderCutoff;
        return Result<bool>.Success(true);
    }
}
