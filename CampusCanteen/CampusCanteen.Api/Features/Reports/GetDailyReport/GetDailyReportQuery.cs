namespace CampusCanteen.Api.Features.Reports.GetDailyReport;

public sealed record GetDailyReportQuery(
    DateOnly From,
    DateOnly To,
    Guid? MenuItemId = null,
    string? Source = null,
    string? Scenario = null);