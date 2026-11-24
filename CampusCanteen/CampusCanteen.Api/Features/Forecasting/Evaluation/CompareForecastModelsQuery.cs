namespace CampusCanteen.Api.Features.Forecasting.Evaluation;

public sealed record CompareForecastModelsQuery(
    DateOnly From,
    DateOnly To,
    string? Source = null,
    string? Scenario = null,
    int TrainingDays = 60);

public sealed record CompareForecastModelsResponse(
    string Source,
    string? Scenario,
    DateOnly HistoryFrom,
    DateOnly HistoryThrough,
    ForecastComparisonResult Comparison,
    string? Warning);