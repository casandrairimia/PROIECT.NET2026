namespace CampusCanteen.Api.Features.DailyMenus.DuplicateDailyMenu;

public sealed record DuplicateDailyMenuCommand(Guid SourceMenuId, DateOnly Date);
