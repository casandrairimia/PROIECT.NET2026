namespace CampusCanteen.Api.Features.Forecasting.Ssa;

public sealed record SsaForecastPoint(
    int Step,
    double PredictedPortions,
    double LowerBound,
    double UpperBound);

public sealed record SsaForecastResult(
    int TrainingDays,
    int Horizon,
    double ConfidenceLevel,
    IReadOnlyList<SsaForecastPoint> Predictions);