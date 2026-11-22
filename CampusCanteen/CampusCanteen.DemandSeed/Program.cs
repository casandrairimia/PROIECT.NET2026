
using CampusCanteen.Api.Common.Calendar;
using CampusCanteen.Api.Domain.MenuItems;
using CampusCanteen.Api.Infrastructure.Persistence;
using CampusCanteen.DemandSeed;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

// Generate synthetic demand for one complete year.

var lastDate = new DateOnly(2026, 11, 20);
var firstDate = lastDate.AddYears(-1).AddDays(1);

var scenarios = new[]
{
    new ScenarioConfig("realistic", 20261121),
    new ScenarioConfig("noise", 20261122),
    new ScenarioConfig("trend", 20261123),
    new ScenarioConfig("shock", 20261124)
};

// The number of products offered daily per category.

var dailyMenuStructure = new[]
{
    new CategorySelection(DishCategory.Soup, 2),
    new CategorySelection(DishCategory.Main, 5),
    new CategorySelection(DishCategory.Side, 3),
    new CategorySelection(DishCategory.Salad, 2),
    new CategorySelection(DishCategory.Dessert, 2),
    new CategorySelection(DishCategory.Bread, 1)
};

const string demoPrefix = "[DEMO] ";


if (args.Length != 2 ||
    args[0] != "--database")
{
    Console.WriteLine(
        "Usage: --database <development-sqlite-path>");
    return;
}

var databasePath = Path.GetFullPath(args[1]);

if (!string.Equals(
        Path.GetFileName(databasePath),
        "campuscanteen-dev.db",
        StringComparison.OrdinalIgnoreCase))
{
    throw new InvalidOperationException(
        "Only campuscanteen-dev.db can be seeded.");
}

if (!File.Exists(databasePath))
{
    throw new FileNotFoundException(
        "Development database not found.",
        databasePath);
}

if (string.Equals(
        Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT"),
        "Production",
        StringComparison.OrdinalIgnoreCase) ||
    string.Equals(
        Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT"),
        "Production",
        StringComparison.OrdinalIgnoreCase))
{
    throw new InvalidOperationException(
        "Synthetic data seeding is disabled in production.");
}

var connectionString = new SqliteConnectionStringBuilder
{
    DataSource = databasePath
}.ToString();

var options =
    new DbContextOptionsBuilder<CampusCanteenDbContext>()
        .UseSqlite(connectionString)
        .ConfigureWarnings(warnings => warnings
            .Ignore(RelationalEventId.PendingModelChangesWarning))
        .Options;

await using var db =
    new CampusCanteenDbContext(options);


await db.Database.MigrateAsync();

await db.Database.ExecuteSqlRawAsync(
    """
    CREATE TABLE IF NOT EXISTS SyntheticDemandObservations (
        Scenario TEXT NOT NULL,
        Date TEXT NOT NULL,
        MenuItemId TEXT NOT NULL,
        MenuItemName TEXT NOT NULL,
        PortionsSold INTEGER NOT NULL,
        Seed INTEGER NOT NULL,
        GeneratedAtUtc TEXT NOT NULL,
        CONSTRAINT PK_SyntheticDemandObservations
            PRIMARY KEY (Scenario, Date, MenuItemId)
    );
    """);

await using var transaction =
    await db.Database.BeginTransactionAsync();

var definitions = DemoDishCatalog.All;

var duplicateNames = definitions
    .GroupBy(
        product => product.Name,
        StringComparer.OrdinalIgnoreCase)
    .Where(group => group.Count() > 1)
    .Select(group => group.Key)
    .ToArray();

if (duplicateNames.Length > 0)
{
    throw new InvalidOperationException(
        "Duplicate demo product names: " +
        string.Join(", ", duplicateNames));
}


var existingDemoItems = await db.MenuItems
    .AsNoTracking()
    .Where(item => item.Title.StartsWith(demoPrefix))
    .ToListAsync();

var existingByTitle = existingDemoItems
    .GroupBy(
        item => item.Title,
        StringComparer.OrdinalIgnoreCase)
    .ToDictionary(
        group => group.Key,
        group => group.First(),
        StringComparer.OrdinalIgnoreCase);

var dishes = new List<DemoDish>();

int insertedProducts = 0;

foreach (var definition in definitions)
{
    string title = demoPrefix + definition.Name;

    Guid itemId;

    if (existingByTitle.TryGetValue(
            title,
            out var existing))
    {
        itemId = existing.Id;
    }
    else
    {
        string description =
            "Demo canteen product for synthetic demand forecasting. " +
            "Ingredients and allergens are illustrative.";

        var created = MenuItem.Create(
            title,
            description,
            definition.Price,
            definition.Ingredients,
            definition.Allergens);

        if (created.IsFailure)
        {
            throw new InvalidOperationException(
                $"Cannot create {title}: " +
                created.Error.Message);
        }

        db.MenuItems.Add(created.Value);

        itemId = created.Value.Id;
        insertedProducts++;
    }

    dishes.Add(new DemoDish(
        itemId,
        title,
        definition.Category,
        definition.Popularity));
}

await db.SaveChangesAsync();
db.ChangeTracker.Clear();

Console.WriteLine("====================================");
Console.WriteLine("DEMO PRODUCT CATALOG");
Console.WriteLine("====================================");

Console.WriteLine(
    $"Total demo products: {dishes.Count}");

Console.WriteLine(
    $"New products inserted: {insertedProducts}");

// Validate that all categories contain enough products.

foreach (var selection in dailyMenuStructure)
{
    int available = dishes.Count(
        dish => dish.Category == selection.Category);

    if (available < selection.Count)
    {
        throw new InvalidOperationException(
            $"Not enough products in category {selection.Category}. " +
            $"Required: {selection.Count}, available: {available}.");
    }
}

var calendar = new AcademicCalendar();

var operatingDays = Enumerable
    .Range(
        0,
        lastDate.DayNumber - firstDate.DayNumber + 1)
    .Select(offset => firstDate.AddDays(offset))
    .Where(calendar.IsOperatingDay)
    .ToArray();

if (operatingDays.Length == 0)
{
    throw new InvalidOperationException(
        "No operating days found for the selected period.");
}

Console.WriteLine();
Console.WriteLine("====================================");
Console.WriteLine("ACADEMIC CALENDAR");
Console.WriteLine("====================================");

Console.WriteLine($"From: {firstDate:yyyy-MM-dd}");
Console.WriteLine($"To: {lastDate:yyyy-MM-dd}");

Console.WriteLine(
    $"Operating days: {operatingDays.Length}");

var menuRandom = new Random(20260001);

var dailyMenus = new List<DailyMenuPlan>();

foreach (var date in operatingDays)
{
    var offered = new List<DemoDish>();

    foreach (var selection in dailyMenuStructure)
    {
        var candidates = dishes
            .Where(dish =>
                dish.Category == selection.Category)
            .ToArray();

        // Fisher-Yates shuffle for random menu selection.

        for (int i = candidates.Length - 1; i > 0; i--)
        {
            int j = menuRandom.Next(i + 1);

            (candidates[i], candidates[j]) =
                (candidates[j], candidates[i]);
        }

        offered.AddRange(
            candidates.Take(selection.Count));
    }

    dailyMenus.Add(
        new DailyMenuPlan(
            date,
            offered.ToArray()));
}

Console.WriteLine();
Console.WriteLine("====================================");
Console.WriteLine("DAILY MENUS");
Console.WriteLine("====================================");

Console.WriteLine(
    $"Generated menus: {dailyMenus.Count}");

Console.WriteLine(
    $"Products per menu: {dailyMenuStructure.Sum(x => x.Count)}");

Console.WriteLine();
Console.WriteLine("====================================");
Console.WriteLine("DEMAND GENERATION");
Console.WriteLine("====================================");

foreach (var scenario in scenarios)
{
    var observations = GenerateScenario(
        scenario,
        dailyMenus,
        calendar);

    await db.SyntheticDemandObservations
        .Where(item => item.Scenario == scenario.Name)
        .ExecuteDeleteAsync();

    db.SyntheticDemandObservations
        .AddRange(observations);

    await db.SaveChangesAsync();
    
    db.ChangeTracker.Clear();

    Console.WriteLine();
    Console.WriteLine($"Scenario: {scenario.Name}");

    Console.WriteLine(
        $"  Observations: {observations.Count}");

    Console.WriteLine(
        $"  Total portions: {observations.Sum(x => (long)x.PortionsSold)}");

    Console.WriteLine(
        $"  Seed: {scenario.Seed}");
}

await transaction.CommitAsync();

Console.WriteLine();
Console.WriteLine("====================================");
Console.WriteLine("SYNTHETIC DATA GENERATION COMPLETE");
Console.WriteLine("====================================");

Console.WriteLine(
    $"Products in catalog: {dishes.Count}");

Console.WriteLine(
    $"Operating days: {operatingDays.Length}");

Console.WriteLine(
    $"Scenarios generated: {scenarios.Length}");

Console.WriteLine(
    $"Total observations: " +
    $"{operatingDays.Length * dailyMenuStructure.Sum(x => x.Count) * scenarios.Length}");
static List<SyntheticDemandObservation> GenerateScenario(
    ScenarioConfig scenario,
    IReadOnlyList<DailyMenuPlan> dailyMenus,
    AcademicCalendar calendar)
{
    var random = new Random(scenario.Seed);

    var observations =
        new List<SyntheticDemandObservation>();

    for (int dayIndex = 0;
         dayIndex < dailyMenus.Count;
         dayIndex++)
    {
        var menu = dailyMenus[dayIndex];

        // Determine the number of customers for this day.

        int customers = GenerateCustomerCount(
            scenario.Name,
            dayIndex,
            dailyMenus.Count,
            menu.Date,
            calendar,
            random);

        // Customers can buy from multiple categories.
        //
        // Example:
        // 1 main course + 1 soup + 1 bread.

        foreach (var categoryGroup in menu.Dishes
                     .GroupBy(dish => dish.Category))
        {
            var offered = categoryGroup.ToArray();

            var portions = new int[offered.Length];

            double purchaseProbability =
                GetPurchaseProbability(categoryGroup.Key);

            double weightSum =
                offered.Sum(dish => dish.Popularity);

            if (weightSum <= 0)
            {
                throw new InvalidOperationException(
                    "Dish popularity weights must be positive.");
            }

            // Simulate each customer's purchasing decision.

            for (int customer = 0;
                 customer < customers;
                 customer++)
            {
                // A customer may skip this category.

                if (random.NextDouble() >= purchaseProbability)
                {
                    continue;
                }

                // Select a dish based on popularity.

                double roll =
                    random.NextDouble() * weightSum;

                int selected = offered.Length - 1;

                for (int j = 0; j < offered.Length; j++)
                {
                    roll -= offered[j].Popularity;

                    if (roll < 0)
                    {
                        selected = j;
                        break;
                    }
                }

                portions[selected]++;
            }

            // Save an observation for each offered product.
            //
            // Include products with zero purchases.

            for (int j = 0; j < offered.Length; j++)
            {
                var dish = offered[j];

                observations.Add(
                    new SyntheticDemandObservation(
                        scenario.Name,
                        menu.Date,
                        dish.Id,
                        dish.Name,
                        portions[j],
                        scenario.Seed));
            }
        }
    }

    return observations;
}

static double GetPurchaseProbability(
    DishCategory category)
{
    return category switch
    {
        DishCategory.Main => 0.94,
        DishCategory.Soup => 0.50,
        DishCategory.Side => 0.72,
        DishCategory.Salad => 0.24,
        DishCategory.Dessert => 0.32,
        DishCategory.Bread => 0.68,
        _ => 0.0
    };
}


static int GenerateCustomerCount(
    string scenario,
    int dayIndex,
    int totalDays,
    DateOnly date,
    AcademicCalendar calendar,
    Random random)
{
    // Weekly demand differences.

    double weekdayFactor = date.DayOfWeek switch
    {
        DayOfWeek.Monday => 1.05,
        DayOfWeek.Tuesday => 0.95,
        DayOfWeek.Wednesday => 1.15,
        DayOfWeek.Thursday => 1.00,
        DayOfWeek.Friday => 0.80,
        _ => 0.0
    };

    double academicFactor = calendar.GetPeriod(date) switch
    {
        AcademicPeriodType.Teaching => 1.00,
        AcademicPeriodType.Exams => 0.85,
        AcademicPeriodType.Retakes => 0.65,
        _ => 1.00
    };

    double expected = scenario switch
    {
        // Normal demand with weekly and academic effects.

        "realistic" =>
            110 * weekdayFactor * academicFactor,

        // Independent random customer counts.
        // No trend or weekday seasonality.

        "noise" =>
            random.Next(50, 171),

        // Gradually increasing customer demand.

        "trend" =>
            (70 + dayIndex * 0.45)
            * weekdayFactor
            * academicFactor,

        // Demand suddenly decreases halfway
        // through the historical period.

        "shock" =>
            (dayIndex < totalDays / 2 ? 115 : 65)
            * weekdayFactor
            * academicFactor,

        _ => throw new ArgumentException(
            $"Unknown scenario: {scenario}")
    };

    // Random daily variation.

    double variation = scenario == "noise"
        ? 0
        : (random.NextDouble()
           - random.NextDouble()) * 25;

    return Math.Max(
        0,
        (int)Math.Round(expected + variation));
}


public sealed record ScenarioConfig(
    string Name,
    int Seed);

public sealed record CategorySelection(
    DishCategory Category,
    int Count);

public sealed record DemoDish(
    Guid Id,
    string Name,
    DishCategory Category,
    double Popularity);

public sealed record DailyMenuPlan(
    DateOnly Date,
    IReadOnlyList<DemoDish> Dishes);
