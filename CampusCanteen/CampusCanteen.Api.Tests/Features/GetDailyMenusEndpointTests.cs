using CampusCanteen.Api.Common.Http;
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

        var result = Execute(repository);

        var okResult = Assert.IsType<Ok<IReadOnlyList<GetDailyMenusResponse>>>(result);
        Assert.Empty(okResult.Value!);
    }

    [Fact]
    public void Handle_ReturnsMenusAndTheirEntries()
    {
        var repository = new InMemoryDailyMenuRepository();
        var menu = new DailyMenu(new DateOnly(2026, 10, 20), new TimeOnly(10, 0));
        var entry = new DailyMenuEntry(new Guid("e4a63b19-82d7-4c05-bf31-6d9a2e7c3f03"), 20);

        menu.AddEntry(entry);
        repository.Add(menu);

        var result = Execute(repository);

        var okResult = Assert.IsType<Ok<IReadOnlyList<GetDailyMenusResponse>>>(result);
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

    // Logica endpointului a fost mutata in GetDailyMenusHandler; endpointul doar
    // apeleaza handlerul si mapeaza rezultatul. Testul ruleaza acelasi flux, fara HTTP.
    private static Ok<IReadOnlyList<GetDailyMenusResponse>> Execute(IDailyMenuRepository repository)
    {
        var handler = new GetDailyMenusHandler(repository);
        var result = handler.Handle(new GetDailyMenusQuery());
        return ResultHttpMapper.ToGetDailyMenusResult(result);
    }
}
