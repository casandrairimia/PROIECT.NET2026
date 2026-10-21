using System.Collections.Concurrent;
using CampusCanteen.Api.Domain.MenuItems;

namespace CampusCanteen.Api.Infrastructure;

public sealed class InMemoryMenuItemRepository : IMenuItemRepository
{
    private readonly ConcurrentDictionary<Guid, MenuItem> _items = new();

    
    public bool Add(MenuItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        return _items.TryAdd(item.Id, item);
    }

    
    public MenuItem? GetById(Guid id)
    {
        return _items.TryGetValue(id, out var item) ? item : null;
    }

    
    public IReadOnlyList<MenuItem> GetAll()
    {
        return _items.Values.ToList();
    }

    
    public bool Update(MenuItem item)
    {
        ArgumentNullException.ThrowIfNull(item);

        while (_items.TryGetValue(item.Id, out var current))
        {
            if (_items.TryUpdate(item.Id, item, current))
            {
                return true;
            }
        }

        return false;
    }
    
    public bool Delete(Guid id)
    {
        return _items.TryRemove(id, out _);
    }
}