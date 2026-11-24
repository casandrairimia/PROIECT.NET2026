namespace CampusCanteen.Api.Features.Reports.GetDailtyReport;

public sealed record DailyDemandDto(
    DateOnly Date,
    Guid MenuItemId,
    string MenuItemName,
    int PortionsSold,
    bool IsSynthetic
);