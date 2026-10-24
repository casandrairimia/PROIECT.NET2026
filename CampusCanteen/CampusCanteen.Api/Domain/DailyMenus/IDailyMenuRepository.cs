using CampusCanteen.Api.Domain.Common;

namespace CampusCanteen.Api.Domain.DailyMenus;

public interface IDailyMenuRepository
{
    Result<bool> Add(DailyMenu menu);
    DailyMenu? GetById(Guid id);
    IReadOnlyList<DailyMenu> GetAll();
    Result<bool> Update(DailyMenu menu);
    Result<bool> Delete(Guid id);
}