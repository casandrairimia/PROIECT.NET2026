using CampusCanteen.Api.Domain.DailyMenus;

namespace CampusCanteen.Api.Repositories;

public interface IDailyMenuRepository
{
    bool Add(DailyMenu menu);
    DailyMenu? GetById(Guid id);
    IReadOnlyList<DailyMenu> GetAll();
    bool Update(DailyMenu menu);
    bool Delete(Guid id);
}