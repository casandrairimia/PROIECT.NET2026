using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Features.Reports.GetDailyReport;
using CampusCanteen.Api.Features.Reports.GetOrderReport;

namespace CampusCanteen.Api.Features.Reports;

public static class ReportEndpoints
{
    public static void MapReportEndpoints(
        this WebApplication app)
    {
        var v1 = app.MapGroup("/api/v1/reports");

        // The order report is for the canteen admin only.
        GetOrderReportEndpoint.Map(
            v1.MapGroup(string.Empty).RequireAuthorization(AuthPolicies.CanteenAdmin),
            "V1");

        GetDailyReportEndpoint.Map(
            v1.MapGroup(string.Empty).RequireAuthorization(AuthPolicies.KitchenStaff),
            "V1");

        var legacy = app.MapGroup("/api/reports");

        GetOrderReportEndpoint.Map(
            legacy.MapGroup(string.Empty).RequireAuthorization(AuthPolicies.CanteenAdmin),
            string.Empty);

        GetDailyReportEndpoint.Map(
            legacy.MapGroup(string.Empty).RequireAuthorization(AuthPolicies.KitchenStaff),
            string.Empty);
    }
}
