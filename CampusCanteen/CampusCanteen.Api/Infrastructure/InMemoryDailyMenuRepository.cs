using System.Collections.Concurrent;
using CampusCanteen.Api.Domain.DailyMenus;

namespace CampusCanteen.Api.Infrastructure;

public sealed class InMemoryDailyMenuRepository : IDailyMenuRepository
{
    private readonly ConcurrentDictionary<Guid, DailyMenu> _menus = new();

    public bool Add(DailyMenu menu)
    {
        ArgumentNullException.ThrowIfNull(menu);
        return _menus.TryAdd(menu.Id, menu);
    }

    public DailyMenu? GetById(Guid id) =>
        _menus.TryGetValue(id, out var menu) ? menu : null;

    public IReadOnlyList<DailyMenu> GetAll() =>
        _menus.Values
            .OrderBy(m => m.Date)
            .ToList()
            .AsReadOnly();

    public bool Update(DailyMenu menu)
    {
        ArgumentNullException.ThrowIfNull(menu);

        if (!_menus.TryGetValue(menu.Id, out var existing))
            return false;

        return _menus.TryUpdate(menu.Id, menu, existing);
    }

    public bool Delete(Guid id) => _menus.TryRemove(id, out _);
}