namespace CampusCanteen.Api.Domain.DailyMenus;

public interface IDailyMenuRepository
{
    bool Add(DailyMenu menu);
    DailyMenu? GetById(Guid id);
    IReadOnlyList<DailyMenu> GetAll();
    bool Update(DailyMenu menu);
    bool Delete(Guid id);
}