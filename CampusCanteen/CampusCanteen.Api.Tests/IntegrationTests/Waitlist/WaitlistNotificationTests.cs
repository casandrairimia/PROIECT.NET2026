using CampusCanteen.Api.Domain.Auth;
using CampusCanteen.Api.Domain.DailyMenus;
using CampusCanteen.Api.Domain.MenuItems;
using CampusCanteen.Api.Domain.Waitlist;
using CampusCanteen.Api.Infrastructure.Persistence;
using CampusCanteen.Api.Tests.Infrastructure;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;

namespace CampusCanteen.Api.Tests.IntegrationTests.Waitlist;

public sealed class WaitlistNotificationTests
{
    [Fact]
    public async Task Waitlist_table_is_created_and_accessible()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CampusCanteenDbContext>();

        // Verify table exists by querying it
        var count = db.StockWaitlist.Count();
        count.Should().Be(0);
    }
    [Fact]
    public async Task Waiting_students_are_ordered_by_instant_across_time_zones()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CampusCanteenDbContext>();
        var repository = scope.ServiceProvider.GetRequiredService<IStockWaitlistRepository>();
        var entryId = Guid.NewGuid();
        var day = new DateOnly(2026, 12, 9);
        var first = StockWaitlistEntry.Create(Guid.NewGuid(), entryId, day,
            new DateTimeOffset(2026, 12, 9, 12, 0, 0, TimeSpan.FromHours(3))).Value;
        var second = StockWaitlistEntry.Create(Guid.NewGuid(), entryId, day,
            new DateTimeOffset(2026, 12, 9, 10, 0, 0, TimeSpan.Zero)).Value;
        var other = StockWaitlistEntry.Create(Guid.NewGuid(), Guid.NewGuid(), day,
            first.EnrolledAt.AddMinutes(-1)).Value;
        db.StockWaitlist.AddRange(second, other, first);
        await db.SaveChangesAsync();

        var waiting = await repository.GetAllForEntryAsync(entryId, CancellationToken.None);

        waiting.Select(e => e.Id).Should().Equal(first.Id, second.Id);
    }
}
