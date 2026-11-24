namespace CampusCanteen.Api.Features.Forecasting.Baselines;

public sealed record DailyDemandPoint(
    DateOnly Date,
    double PortionsSold);

public sealed record BaselinePrediction(
    DateOnly Date,
    double? SeasonalNaive,
    double? FourWeekAverage,
    int FourWeekSamples);