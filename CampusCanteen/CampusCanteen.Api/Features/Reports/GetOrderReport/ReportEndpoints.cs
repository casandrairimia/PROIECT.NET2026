using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Features.Reports.GetOrderReport;

namespace CampusCanteen.Api.Features.Reports;

public static class ReportEndpoints
{
    public static void MapReportEndpoints(this WebApplication app)
    {
        GetOrderReportEndpoint.Map(
            app.MapGroup("/api/v1/reports").RequireAuthorization(AuthPolicies.CanteenAdmin),
            "V1");

        GetOrderReportEndpoint.Map(
            app.MapGroup("/api/reports").RequireAuthorization(AuthPolicies.CanteenAdmin),
            string.Empty);
    }
}