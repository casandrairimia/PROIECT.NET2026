using CampusCanteen.Api.Features.Reports.GetDailyReport;
using CampusCanteen.Api.Features.Reports.GetOrderReport;

namespace CampusCanteen.Api.Features.Reports;

public static class ReportEndpoints
{
    public static void MapReportEndpoints(
        this WebApplication app)
    {
        var v1 = app.MapGroup("/api/v1/reports");

        GetOrderReportEndpoint.Map(
            v1,
            "V1");

        GetDailyReportEndpoint.Map(
            v1,
            "V1");

        var legacy = app.MapGroup("/api/reports");

        GetOrderReportEndpoint.Map(
            legacy,
            string.Empty);

        GetDailyReportEndpoint.Map(
            legacy,
            string.Empty);
    }
}