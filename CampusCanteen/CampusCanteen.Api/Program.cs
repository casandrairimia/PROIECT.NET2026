using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Features.DailyMenus;
using CampusCanteen.Api.Features.MenuItems;
using CampusCanteen.Api.Features.Orders;
using CampusCanteen.Api.Features.PickupWindows;
using CampusCanteen.Api.Features.KitchenOrders;
using CampusCanteen.Api.Infrastructure.Persistence;
using CampusCanteen.Api.Features.Reports;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
// The connection string is read when a context is created, so a test host can override the configuration.
builder.Services.AddSqlitePersistence(options => options.UseSqlite(
    builder.Configuration.GetConnectionString(PersistenceServiceCollectionExtensions.ConnectionStringName)
    ?? throw new InvalidOperationException(
        $"Connection string '{PersistenceServiceCollectionExtensions.ConnectionStringName}' is not configured.")));
builder.Services.AddSingleton<TimeProvider>(TimeProvider.System);
builder.Services.AddSingleton<TimeZoneInfo>(
    TimeZoneInfo.FindSystemTimeZoneById("Europe/Bucharest"));
builder.Services.AddCqrsHandlers();

var app = builder.Build();

// Fresh databases get their schema here (EnsureCreated); existing databases are not dropped or reseeded.
await app.Services.InitializeDatabaseAsync();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.MapMenuItemEndpoints();
app.MapDailyMenuEndpoints();
app.MapPickupWindowEndpoints();
app.MapKitchenOrderEndpoints();
app.MapOrderEndpoints();
app.MapReportEndpoints();

var summaries = new[]
{
    "Freezing", "Bracing", "Chilly", "Cool", "Mild", "Warm", "Balmy", "Hot", "Sweltering", "Scorching"
};

app.MapGet("/weatherforecast", () =>
    {
        var forecast = Enumerable.Range(1, 5).Select(index =>
                new WeatherForecast
                (
                    DateOnly.FromDateTime(DateTime.Now.AddDays(index)),
                    Random.Shared.Next(-20, 55),
                    summaries[Random.Shared.Next(summaries.Length)]
                ))
            .ToArray();
        return forecast;
    })
    .WithName("GetWeatherForecast");

app.Run();

record WeatherForecast(DateOnly Date, int TemperatureC, string? Summary)
{
    public int TemperatureF => 32 + (int)(TemperatureC / 0.5556);
}

public partial class Program { }
