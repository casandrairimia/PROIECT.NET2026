namespace CampusCanteen.Api.Features.Favorites;

public sealed class FavoriteMenuWorker(
    IServiceScopeFactory scopes,
    TimeProvider clock,
    ILogger<FavoriteMenuWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1), clock);
        do
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var emails = scope.ServiceProvider.GetRequiredService<FavoriteMenuEmails>();
                await emails.QueueAsync(clock.GetUtcNow(), stoppingToken);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning("Favorite menu check failed ({Reason}). Retrying in one minute.", ex.GetType().Name);
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
