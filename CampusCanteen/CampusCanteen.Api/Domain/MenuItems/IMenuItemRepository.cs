namespace DefaultNamespace;

public interface IMenuItemRepository
{
    bool Add(MenuItem item);

    MenuItem? GetById(Guid id);

    IReadOnlyList<MenuItem> GetAll();

    bool Update(MenuItem item);

    bool Delete(Guid id);
}