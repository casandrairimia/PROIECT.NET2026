namespace CampusCanteen.Api.Features.Forecasting.GetDemandForecast;

public sealed record GetDemandForecastQuery(
    int Days = 5,
    string? Source = null,
    string? Scenario = null,
    string? Model = null,
    Guid? MenuItemId = null);
