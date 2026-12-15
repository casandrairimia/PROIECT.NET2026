using System.Collections.Concurrent;
using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Domain.DailyMenus;

namespace CampusCanteen.Api.Infrastructure;

public sealed class InMemoryDailyMenuRepository : IDailyMenuRepository
{
    private readonly ConcurrentDictionary<Guid, DailyMenu> _items = new();
    private readonly object _writeLock = new();

    public Task <Result<bool>> AddAsync(DailyMenu menu, CancellationToken cancellationToken = default)
    {
        if (menu is null)
            return Task.FromResult(Result<bool>.Failure(Error.Validation("DailyMenu.Required", "DailyMenu is required.")));
        lock (_writeLock)
        {
            if (_items.ContainsKey(menu.Id))
                return Task.FromResult(Result<bool>.Failure(Error.Conflict("DailyMenu.DuplicateId", "DailyMenu with this ID already exists.")));

            if (_items.Values.Any(existing => existing.Date == menu.Date))
                return Task.FromResult(DateAlreadyExists());

            return Task.FromResult(_items.TryAdd(menu.Id, menu)
                ? Result<bool>.Success(true)
                : Result<bool>.Failure(Error.Conflict("DailyMenu.DuplicateId", "DailyMenu with this ID already exists.")));
        }
    }

    public Task <DailyMenu?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult(_items.TryGetValue(id, out var item) ? item : null);

    public Task<bool> ExistsOnDateAsync(DateOnly date, CancellationToken cancellationToken = default) =>
        Task.FromResult(_items.Values.Any(menu => menu.Date == date));

    public Task<IReadOnlyList<DailyMenu>> GetAllAsync(CancellationToken cancellationToken = default) =>Task.FromResult<IReadOnlyList<DailyMenu>>(_items.Values.OrderBy(menu => menu.Date).ToArray());

    public Task <Result<bool>> UpdateAsync(DailyMenu menu, CancellationToken cancellationToken = default)
    {
        if (menu is null)
            return Task.FromResult(Result<bool>.Failure(Error.Validation("DailyMenu.Required", "DailyMenu is required.")));
        lock (_writeLock)
        {
            if (!_items.ContainsKey(menu.Id))
                return Task.FromResult(Result<bool>.Failure(Error.NotFound("DailyMenu.NotFound", "DailyMenu not found.")));

            if (_items.Values.Any(existing => existing.Id != menu.Id && existing.Date == menu.Date))
                return Task.FromResult(DateAlreadyExists());

            _items[menu.Id] = menu;
            return Task.FromResult(Result<bool>.Success(true));
        }
    }

    public Task<Result<bool>> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        lock (_writeLock)
        {
            var result = _items.TryRemove(id, out _)
            ? Result<bool>.Success(true)
            : Result<bool>.Failure(Error.NotFound("DailyMenu.NotFound", "DailyMenu not found."));
            return Task.FromResult(result);
        }
    }

    private static Result<bool> DateAlreadyExists() =>
        Result<bool>.Failure(Error.Conflict("DailyMenu.DateAlreadyExists", "A daily menu already exists for the selected date."));
}
