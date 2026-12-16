using CampusCanteen.Api.Features.Favorites;
using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Features.Auth;
using CampusCanteen.Api.Infrastructure.Auth;
using CampusCanteen.Api.Infrastructure.Email;
using CampusCanteen.Api.Features.DailyMenus;
using CampusCanteen.Api.Features.MenuItems;
using CampusCanteen.Api.Features.Orders;
using CampusCanteen.Api.Features.PickupWindows;
using CampusCanteen.Api.Features.KitchenOrders;
using CampusCanteen.Api.Features.KitchenStock;
using CampusCanteen.Api.Infrastructure.Persistence;
using CampusCanteen.Api.Features.Reports;
using CampusCanteen.Api.Features.Reviews;
using CampusCanteen.Api.Features.StudentProfiles;
using CampusCanteen.Api.Features.Forecasting;
using CampusCanteen.Api.Features.Notifications;
using CampusCanteen.Api.Features.Waitlist;
using CampusCanteen.Api.Features.Waitlist.JoinWaitlist;
using CampusCanteen.Api.Features.Waitlist.LeaveWaitlist;
using Microsoft.EntityFrameworkCore;

// Local settings such as Email__Password from a git-ignored .env in the working directory
// (CampusCanteen.Api when started with dotnet run). Variables already set in the environment win.
// Loaded before the builder so the default environment-variable configuration source reads them.
DotNetEnv.Env.NoClobber().Load();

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
builder.Services.AddStudentAuthentication(builder.Configuration, builder.Environment);
builder.Services.AddEmailSender(builder.Configuration, builder.Environment);
builder.Services.AddCanteenAdminSeeder();
builder.Services.AddKitchenStaffSeeder();
builder.Services.AddScoped<WaitlistNotificationService>();
builder.Services.AddScoped<JoinWaitlistHandler>();
builder.Services.AddScoped<LeaveWaitlistHandler>();
builder.Services.AddHostedService<EmailNotificationDispatcher>();
builder.Services.AddScoped<FavoriteMenuEmails>();
builder.Services.AddHostedService<FavoriteMenuWorker>();
builder.Services.AddOptions<KitchenStockOptions>()
    .BindConfiguration("Kitchen")
    .Validate(options => options.LowStockThreshold > 0, "Kitchen:LowStockThreshold must be positive.")
    .ValidateOnStart();
var app = builder.Build();

// Apply pending schema migrations without recreating or reseeding existing data.
await app.Services.InitializeDatabaseAsync();
// Creates the first canteen admin from Admin:Email / Admin:Password when configured and none exists.
await app.Services.SeedCanteenAdminAsync(app.Configuration);
// Creates the kitchen staff accounts listed under Kitchen:Accounts that do not exist yet.
await app.Services.SeedKitchenStaffAsync(app.Configuration);

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapMenuItemEndpoints();
app.MapDailyMenuEndpoints();
app.MapPickupWindowEndpoints();
app.MapKitchenOrderEndpoints();
app.MapKitchenStockEndpoints();
app.MapOrderEndpoints();
app.MapReportEndpoints();
app.MapAuthEndpoints();
app.MapStudentProfileEndpoints();
app.MapFavoriteEndpoints();
app.MapForecastEndpoints();
app.MapNotificationEndpoints();
app.MapReviewEndpoints();
app.MapJoinWaitlist();
app.MapLeaveWaitlist();
app.MapGetMyWaitlist();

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
