using CampusCanteen.Api.Domain.Auth;
using CampusCanteen.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CampusCanteen.Api.Features.Notifications;

public sealed class EmailNotificationDispatcher(
    IServiceScopeFactory scopes,
    TimeProvider clock,
    ILogger<EmailNotificationDispatcher> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                if (await DispatchBatchAsync(stoppingToken))
                    continue;
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                log.LogWarning("Email notification batch delayed ({Reason}).", ex.GetType().Name);
            }

            await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
        }
    }

    private async Task<bool> DispatchBatchAsync(CancellationToken ct)
    {
        using var scope = scopes.CreateScope();
        var services = scope.ServiceProvider;
        var db = services.GetRequiredService<CampusCanteenDbContext>();
        var sender = services.GetRequiredService<IEmailSender>();
        var now = clock.GetUtcNow().ToUnixTimeSeconds();
        var batch = await db.EmailDeliveries.AsNoTracking()
            .Where(delivery => delivery.DueAt <= now)
            .OrderBy(delivery => delivery.Id)
            .Take(32)
            .ToListAsync(ct);

        foreach (var delivery in batch)
        {
            var current = clock.GetUtcNow().ToUnixTimeSeconds();
            var row = db.EmailDeliveries.Where(item => item.Id == delivery.Id);
            var lease = current + 90;
            if (await row.Where(item => item.DueAt == delivery.DueAt)
                    .ExecuteUpdateAsync(set => set.SetProperty(item => item.DueAt, lease), ct) == 0)
                continue;

            var claimed = row.Where(item => item.DueAt == lease);
            if (delivery.ExpiresAt <= current)
            {
                await claimed.ExecuteDeleteAsync(ct);
                continue;
            }

            try
            {
                await sender.SendAsync(delivery.To, delivery.Subject, delivery.Body, ct);
            }
            catch (Exception ex) when (!ct.IsCancellationRequested)
            {
                var attempt = delivery.Attempts + 1;
                var next = Math.Min(delivery.ExpiresAt, current + (10L << Math.Min(attempt, 10)));
                log.LogWarning("Email notification {Id} failed on attempt {Attempt} ({Reason}).",
                    delivery.Id, attempt, ex.GetType().Name);
                await claimed.ExecuteUpdateAsync(set => set.SetProperty(item => item.DueAt, next)
                    .SetProperty(item => item.Attempts, attempt), ct);
                continue;
            }

            await claimed.ExecuteDeleteAsync(ct);
        }

        return batch.Count == 32;
    }
}
