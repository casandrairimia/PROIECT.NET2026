using CampusCanteen.Api.Domain.DailyMenus;
using CampusCanteen.Api.Features.DailyMenus.GetDailyMenus;
using CampusCanteen.Api.Infrastructure;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Tests.Features.DailyMenus;

public class GetDailyMenusEndpointTests
{
    [Fact]
    public void Handle_WhenThereAreNoMenus_ReturnsEmptyOkResponse()
    {
        var repository = new InMemoryDailyMenuRepository();

        var result = GetDailyMenusEndpoint.Handle(repository);

        var okResult = Assert.IsType<Ok<List<GetDailyMenusResponse>>>(result);
        Assert.Empty(okResult.Value!);
    }

    [Fact]
    public void Handle_ReturnsMenusAndTheirEntries()
    {
        var repository = new InMemoryDailyMenuRepository();
        var menu = DailyMenu.Create(
            Guid.NewGuid(),
            new DateOnly(2026, 10, 20),
            new TimeOnly(10, 0)).Value!;
        var entry = DailyMenuEntry.Create(
            Guid.NewGuid(),
            Guid.NewGuid(),
            20).Value!;

        menu.AddEntry(entry);
        repository.Add(menu);

        var result = GetDailyMenusEndpoint.Handle(repository);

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