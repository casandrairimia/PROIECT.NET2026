using CampusCanteen.Api.Domain.Common;

namespace CampusCanteen.Api.Domain.MenuItems;

public interface IMenuItemRepository
{
    Result<bool> Add(MenuItem item);

    MenuItem? GetById(Guid id);

    IReadOnlyList<MenuItem> GetAll();

    Result<bool> Update(MenuItem item);

    Result<bool> Delete(Guid id);
}
