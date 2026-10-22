using CampusCanteen.Api.Domain.DailyMenus;
using CampusCanteen.Api.Features.DailyMenus.GetDailyMenus;
using CampusCanteen.Api.Infrastructure;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Tests.Features.DailyMenus;

public class GetDailyMenusEndpointTests
{
    [Fact]
    public void GivenNoMenus_WhenEndpointIsHandled_ThenReturnsEmptyOkResponse()
    {
        var repository = new InMemoryDailyMenuRepository();

        var result = GetDailyMenusEndpoint.Handle(repository);

        var okResult = Assert.IsType<Ok<List<GetDailyMenusResponse>>>(result);
        Assert.Empty(okResult.Value!);
    }

    [Fact]
    public void GivenMenusWithEntries_WhenEndpointIsHandled_ThenReturnsMenusAndTheirEntries()
    {
        var repository = new InMemoryDailyMenuRepository();
        var menu = new DailyMenu(
            new Guid("a17c4e92-6b35-4d81-9f20-7a3c5e8b1d01"),
            new DateOnly(2026, 10, 20),
            new TimeOnly(10, 0));
        var entry = new DailyMenuEntry(
            new Guid("c9b26a54-1d87-43f0-a6e2-5b8d0c7f2a02"),
            new Guid("e4a63b19-82d7-4c05-bf31-6d9a2e7c3f03"),
            20);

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