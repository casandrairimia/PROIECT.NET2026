using CampusCanteen.Api.Features.Forecasting.Baselines;
using CampusCanteen.Api.Features.Forecasting.Evaluation;

namespace CampusCanteen.Api.Features.Forecasting.GetDemandForecast;

public sealed record ForecastDayPrediction(
    DateOnly Date,
    double PredictedPortions,
    double? LowerBound = null,
    double? UpperBound = null);

public sealed record GetDemandForecastResponse(
    string Source,
    string? Scenario,
    DateOnly HistoryFrom,
    DateOnly HistoryThrough,
    int Days,
    IReadOnlyList<BaselinePrediction> Predictions,
    string? Warning)
{
    public string SelectedModel { get; init; } = "";

    public IReadOnlyList<ForecastDayPrediction>
        SelectedPredictions { get; init; } = [];

    public IReadOnlyList<ForecastDayPrediction>
        SsaPredictions { get; init; } = [];

    public string SelectionBasis { get; init; } = "";

    public int ValidationCommonDays { get; init; }

    public IReadOnlyList<ModelEvaluationScore>
        ValidationScores { get; init; } = [];
}