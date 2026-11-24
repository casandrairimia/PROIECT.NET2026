namespace CampusCanteen.Api.Features.Forecasting.Evaluation;

public sealed record EvaluateBaselinesQuery(
    DateOnly From,
    DateOnly To,
    string? Source = null,
    string? Scenario = null,
    int TrainingDays = 60);

public sealed record EvaluateBaselinesResponse(
    string Source,
    string? Scenario,
    DateOnly HistoryFrom,
    DateOnly HistoryThrough,
    BaselineBacktestResult Evaluation,
    string? Warning);