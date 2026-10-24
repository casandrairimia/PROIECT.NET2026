using System.Collections.Concurrent;
using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Domain.DailyMenus;

namespace CampusCanteen.Api.Infrastructure;

public sealed class InMemoryDailyMenuRepository : IDailyMenuRepository
{
    private readonly ConcurrentDictionary<Guid, DailyMenu> _items = new();

    public Result<bool> Add(DailyMenu menu)
    {
        if (menu is null)
            return Result<bool>.Failure(Error.Validation("DailyMenu.Required", "DailyMenu is required."));
        return _items.TryAdd(menu.Id, menu)
            ? Result<bool>.Success(true)
            : Result<bool>.Failure(Error.Conflict("DailyMenu.DuplicateId", "DailyMenu with this ID already exists."));
    }

    public DailyMenu? GetById(Guid id) => _items.TryGetValue(id, out var item) ? item : null;

    public IReadOnlyList<DailyMenu> GetAll() => _items.Values.OrderBy(menu => menu.Date).ToArray();

    public Result<bool> Update(DailyMenu menu)
    {
        if (menu is null)
            return Result<bool>.Failure(Error.Validation("DailyMenu.Required", "DailyMenu is required."));
        while (_items.TryGetValue(menu.Id, out var current))
        {
            if (_items.TryUpdate(menu.Id, menu, current))
                return Result<bool>.Success(true);
        }
        return Result<bool>.Failure(Error.NotFound("DailyMenu.NotFound", "DailyMenu not found."));
    }

    public Result<bool> Delete(Guid id) => _items.TryRemove(id, out _)
        ? Result<bool>.Success(true)
        : Result<bool>.Failure(Error.NotFound("DailyMenu.NotFound", "DailyMenu not found."));
}
