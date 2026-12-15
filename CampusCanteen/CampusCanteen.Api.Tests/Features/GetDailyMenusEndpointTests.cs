using CampusCanteen.Api.Domain.DailyMenus;
using CampusCanteen.Api.Features.DailyMenus.GetDailyMenus;
using CampusCanteen.Api.Infrastructure;

namespace CampusCanteen.Api.Tests.Features.DailyMenus;

public class GetDailyMenusEndpointTests
{
    [Fact]
    public async Task GivenNoMenus_WhenHandlingGetDailyMenus_ThenReturnsEmptyOkResponse()
    {
        var repository = new InMemoryDailyMenuRepository();
        var handler = new GetDailyMenusHandler(repository);
        var query = new GetDailyMenusQuery();

        var result = await handler.HandleAsync(query, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Empty(result.Value.Items);
    }

    [Fact]
    public async Task GivenMenusWithEntries_WhenHandlingGetDailyMenus_ThenReturnsMenusAndEntries()
    {
        var repository = new InMemoryDailyMenuRepository();
        var menu = DailyMenu.Create(new DateOnly(2026, 10, 20), new TimeOnly(10, 0)).Value;
        var entry = DailyMenuEntry.Create(new Guid("e4a63b19-82d7-4c05-bf31-6d9a2e7c3f03"), 20).Value;

        menu.AddEntry(entry);
        await repository.AddAsync(menu);

        var handler = new GetDailyMenusHandler(repository);
        var query = new GetDailyMenusQuery(IncludeDrafts: true);

        var result = await handler.HandleAsync(query, CancellationToken.None);

        Assert.True(result.IsSuccess);
        var response = Assert.Single(result.Value.Items);
        var responseEntry = Assert.Single(response.Entries);

        Assert.Equal(menu.Id, response.Id);
        Assert.Equal(menu.Date, response.Date);
        Assert.Equal(menu.OrderCutoff, response.OrderCutoff);
        Assert.Equal(menu.IsPublished, response.IsPublished);
        Assert.Equal(entry.Id, responseEntry.Id);
        Assert.Equal(entry.MenuItemId, responseEntry.MenuItemId);
        Assert.Equal(entry.InitialStock, responseEntry.InitialStock);
        Assert.Equal(entry.AvailableStock, responseEntry.AvailableStock);
        Assert.Equal(entry.Version, responseEntry.Version);
    }
}
