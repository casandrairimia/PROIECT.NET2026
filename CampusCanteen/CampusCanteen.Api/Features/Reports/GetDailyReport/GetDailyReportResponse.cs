namespace CampusCanteen.Api.Features.Reports.GetDailyReport;

public sealed record DailyDemandDto(
    DateOnly Date,
    Guid MenuItemId,
    string MenuItemName,
    long PortionsSold,
    bool IsSynthetic);

public sealed record GetDailyReportResponse(
    DateOnly From,
    DateOnly To,
    IReadOnlyList<DailyDemandDto> Items,
    string Source = "real",
    string? Scenario = null);