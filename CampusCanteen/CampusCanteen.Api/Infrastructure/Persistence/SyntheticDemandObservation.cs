namespace CampusCanteen.Api.Infrastructure.Persistence;

public sealed class SyntheticDemandObservation
{
    public string Scenario { get; private set; } = "";
    public DateOnly Date { get; private set; }
    public Guid MenuItemId { get; private set; }
    public string MenuItemName { get; private set; } = "";
    public int PortionsSold { get; private set; }
    public int Seed { get; private set; }
    public DateTimeOffset GeneratedAtUtc { get; private set; }

    public bool IsSynthetic => true;

    private SyntheticDemandObservation() { }

    public SyntheticDemandObservation(
        string scenario,
        DateOnly date,
        Guid menuItemId,
        string menuItemName,
        int portionsSold,
        int seed)
    {
        if (string.IsNullOrWhiteSpace(scenario))
            throw new ArgumentException(
                "Scenario is required.", nameof(scenario));

        if (portionsSold < 0)
            throw new ArgumentOutOfRangeException(
                nameof(portionsSold));

        Scenario = scenario;
        Date = date;
        MenuItemId = menuItemId;
        MenuItemName = menuItemName;
        PortionsSold = portionsSold;
        Seed = seed;
        GeneratedAtUtc = DateTimeOffset.UtcNow;
    }
}