using System.Collections.Concurrent;
using CampusCanteen.Api.Domain.DailyMenus;

namespace CampusCanteen.Api.Repositories;

public sealed class InMemoryDailyMenuRepository : IDailyMenuRepository
{
    private readonly ConcurrentDictionary<Guid, DailyMenu> _menus = new();

    public bool Add(DailyMenu menu) => _menus.TryAdd(menu.Id, menu);

    public DailyMenu? GetById(Guid id) =>
        _menus.TryGetValue(id, out var menu) ? menu : null;

    public IReadOnlyList<DailyMenu> GetAll() => _menus.Values.ToArray();

    public bool Update(DailyMenu menu)
    {
        if (!_menus.TryGetValue(menu.Id, out var current))
        {
            return false;
        }

        return _menus.TryUpdate(menu.Id, menu, current);
    }

    public bool Delete(Guid id) => _menus.TryRemove(id, out _);
}
