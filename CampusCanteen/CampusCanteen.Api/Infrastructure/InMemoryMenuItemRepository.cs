using System.Collections.Concurrent;
using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Domain.MenuItems;

namespace CampusCanteen.Api.Infrastructure;

public sealed class InMemoryMenuItemRepository : IMenuItemRepository
{
    private readonly ConcurrentDictionary<Guid, MenuItem> _items = new();

    public Result<bool> Add(MenuItem item)
    {
        if (item is null)
            return Result<bool>.Failure(Error.Validation("MenuItem.Required", "MenuItem is required."));
        return _items.TryAdd(item.Id, item)
            ? Result<bool>.Success(true)
            : Result<bool>.Failure(Error.Conflict("MenuItem.DuplicateId", "MenuItem with this ID already exists."));
    }

    public MenuItem? GetById(Guid id) => _items.TryGetValue(id, out var item) ? item : null;

    public IReadOnlyList<MenuItem> GetAll() => _items.Values.ToList();

    public Result<bool> Update(MenuItem item)
    {
        if (item is null)
            return Result<bool>.Failure(Error.Validation("MenuItem.Required", "MenuItem is required."));
        while (_items.TryGetValue(item.Id, out var current))
        {
            if (_items.TryUpdate(item.Id, item, current))
                return Result<bool>.Success(true);
        }
        return Result<bool>.Failure(Error.NotFound("MenuItem.NotFound", "MenuItem not found."));
    }

    public Result<bool> Delete(Guid id) => _items.TryRemove(id, out _)
        ? Result<bool>.Success(true)
        : Result<bool>.Failure(Error.NotFound("MenuItem.NotFound", "MenuItem not found."));
}
