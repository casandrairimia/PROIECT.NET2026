using CampusCanteen.Api.Domain.DailyMenus;
using CampusCanteen.Api.Features.DailyMenus.GetDailyMenus;
using CampusCanteen.Api.Infrastructure;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Tests.Features.DailyMenus;

public class GetDailyMenusEndpointTests
{
    [Fact]
    public async Task GivenNoMenus_WhenHandlingGetDailyMenus_ThenReturnsEmptyOkResponse()
    {
        var repository = new InMemoryDailyMenuRepository();

        var result = await GetDailyMenusEndpoint.Handle(repository, CancellationToken.None);

        var okResult = Assert.IsType<Ok<List<GetDailyMenusResponse>>>(result);
        Assert.Empty(okResult.Value!);
    }

    [Fact]
    public async Task GivenMenusWithEntries_WhenHandlingGetDailyMenus_ThenReturnsMenusAndEntries()
    {
        var repository = new InMemoryDailyMenuRepository();
        var menu = DailyMenu.Create(new DateOnly(2026, 10, 20), new TimeOnly(10, 0)).Value;
        var entry = DailyMenuEntry.Create(new Guid("e4a63b19-82d7-4c05-bf31-6d9a2e7c3f03"), 20).Value;

        menu.AddEntry(entry);
        await repository.AddAsync(menu);

        var result = await GetDailyMenusEndpoint.Handle(repository, CancellationToken.None);

        var okResult = Assert.IsType<Ok<List<GetDailyMenusResponse>>>(result);
        var response = Assert.Single(okResult.Value!);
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
