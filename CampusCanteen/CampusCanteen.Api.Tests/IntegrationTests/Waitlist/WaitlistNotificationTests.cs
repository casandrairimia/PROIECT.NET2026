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
}
