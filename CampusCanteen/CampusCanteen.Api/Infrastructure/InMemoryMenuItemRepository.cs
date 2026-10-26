using System.Collections.Concurrent;
using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Domain.MenuItems;

namespace CampusCanteen.Api.Infrastructure;

public sealed class InMemoryMenuItemRepository : IMenuItemRepository
{
    private readonly ConcurrentDictionary<Guid, MenuItem> _items = new();

    public Task <Result<bool>> AddAsync(MenuItem item, CancellationToken cancellationToken = default)
    {
        if (item is null)
            return Task.FromResult(Result<bool>.Failure(Error.Validation("MenuItem.Required", "MenuItem is required.")));
        return Task.FromResult(_items.TryAdd(item.Id, item)
            ? Result<bool>.Success(true)
            : Result<bool>.Failure(Error.Conflict("MenuItem.DuplicateId", "MenuItem with this ID already exists.")));
    }

    public Task <MenuItem?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult(_items.TryGetValue(id, out var item) ? item : null);

    public Task <IReadOnlyList<MenuItem>> GetAllAsync(CancellationToken cancellationToken = default) =>Task.FromResult<IReadOnlyList<MenuItem>>(_items.Values.ToList());

    public Task<Result<bool>> UpdateAsync(MenuItem item, CancellationToken cancellationToken = default)
    {
        if (item is null)
            return Task.FromResult(Result<bool>.Failure(Error.Validation("MenuItem.Required", "MenuItem is required.")));
        while (_items.TryGetValue(item.Id, out var current))
        {
            if (_items.TryUpdate(item.Id, item, current))
                return Task.FromResult(Result<bool>.Success(true));
        }
        return Task.FromResult(Result<bool>.Failure(Error.NotFound("MenuItem.NotFound", "MenuItem not found.")));
    }

    public Task<Result<bool>> DeleteAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult(_items.TryRemove(id, out _)
        ? Result<bool>.Success(true)
        : Result<bool>.Failure(Error.NotFound("MenuItem.NotFound", "MenuItem not found.")));
}
