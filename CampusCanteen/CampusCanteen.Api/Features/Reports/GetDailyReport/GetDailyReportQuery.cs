namespace CampusCanteen.Api.Features.Reports.GetDailyReport;

public sealed record GetDailyReportQuery(
    DateOnly From,
    DateOnly To,
    Guid? MenuItemId = null);