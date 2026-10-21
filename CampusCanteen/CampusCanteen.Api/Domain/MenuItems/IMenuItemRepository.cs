namespace DefaultNamespace;
namespace CampusCanteen.Api.Domain.MenuItems;

public interface IMenuItemRepository
{
    bool Add(MenuItem item);

    MenuItem? GetById(Guid id);

    IReadOnlyList<MenuItem> GetAll();

    bool Update(MenuItem item);

    bool Delete(Guid id);
}