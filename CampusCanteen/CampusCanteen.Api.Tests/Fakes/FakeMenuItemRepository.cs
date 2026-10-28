using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Domain.MenuItems;

namespace CampusCanteen.Api.Tests.Fakes;

public sealed class FakeMenuItemRepository : IMenuItemRepository
{
    private readonly Dictionary<Guid, MenuItem> _items = new();

    public FakeMenuItemRepository(params MenuItem[] items)
    {
        foreach (var item in items)
            _items.Add(item.Id, item);
    }

    public Error? AddFailure { get; init; }
    public Error? UpdateFailure { get; init; }
    public Error? DeleteFailure { get; init; }

    public IReadOnlyCollection<MenuItem> Items => _items.Values;

    public Task<Result<bool>> AddAsync(MenuItem item, CancellationToken cancellationToken = default)
    {
        if (AddFailure is not null)
            return Task.FromResult(Result<bool>.Failure(AddFailure));

        if (!_items.TryAdd(item.Id, item))
            return Task.FromResult(Result<bool>.Failure(Error.Conflict("MenuItem.Duplicate", "Menu item already exists.")));

        return Task.FromResult(Result<bool>.Success(true));
    }

    public Task<MenuItem?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        Task.FromResult(_items.GetValueOrDefault(id));

    public Task<IReadOnlyList<MenuItem>> GetAllAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<MenuItem>>(_items.Values.ToList());

    public Task<Result<bool>> UpdateAsync(MenuItem item, CancellationToken cancellationToken = default)
    {
        if (UpdateFailure is not null)
            return Task.FromResult(Result<bool>.Failure(UpdateFailure));

        if (!_items.ContainsKey(item.Id))
            return Task.FromResult(Result<bool>.Failure(Error.NotFound("MenuItem.NotFound", "Menu item not found.")));

        _items[item.Id] = item;
        return Task.FromResult(Result<bool>.Success(true));
    }

    public Task<Result<bool>> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        if (DeleteFailure is not null)
            return Task.FromResult(Result<bool>.Failure(DeleteFailure));

        if (!_items.Remove(id))
            return Task.FromResult(Result<bool>.Failure(Error.NotFound("MenuItem.NotFound", "Menu item not found.")));

        return Task.FromResult(Result<bool>.Success(true));
    }
}
