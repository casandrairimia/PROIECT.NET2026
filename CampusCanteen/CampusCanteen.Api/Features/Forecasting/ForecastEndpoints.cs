using CampusCanteen.Api.Features.Forecasting.Evaluation;
using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Features.Forecasting.GetDemandForecast;

namespace CampusCanteen.Api.Features.Forecasting;

public static class ForecastEndpoints
{
    public static void MapForecastEndpoints(
        this WebApplication app)
    {
        // Versioned API

        var v1 = app.MapGroup("/api/v1/menu")
            .RequireAuthorization(AuthPolicies.KitchenStaff);

        GetDemandForecastEndpoint.Map(v1, "V1");

        EvaluateBaselinesEndpoint.Map(v1, "V1");

        CompareForecastModelsEndpoint.Map(v1, "V1");

        // Legacy API

        var legacy = app.MapGroup("/api/menu")
            .RequireAuthorization(AuthPolicies.KitchenStaff);

        GetDemandForecastEndpoint.Map(
            legacy,
            string.Empty);

        EvaluateBaselinesEndpoint.Map(
            legacy,
            string.Empty);

        CompareForecastModelsEndpoint.Map(
            legacy,
            string.Empty);
    }
}
