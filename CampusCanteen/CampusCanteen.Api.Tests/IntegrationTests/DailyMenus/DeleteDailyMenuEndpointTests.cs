using CampusCanteen.Api.Domain.Auth;
using System.Net;
using System.Net.Http.Json;
using CampusCanteen.Api.Features.DailyMenus.DeleteDailyMenu;
using CampusCanteen.Api.Tests.Infrastructure;
using FluentAssertions;

namespace CampusCanteen.Api.Tests.IntegrationTests.DailyMenus;

public class DeleteDailyMenuEndpointTests
{
    private static readonly DateOnly MenuDate = new(2026, 10, 29);

    [Fact]
    public async Task Given_MenuWithEntries_When_DeletingDailyMenu_Then_ReturnsNoContentAndRemovesMenuAndEntriesOnly()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        IntegrationTestData.AuthenticateAs(factory, client, UserRole.CanteenAdmin);
        var item = await IntegrationTestData.SeedMenuItemAsync(factory);
        var menu = await IntegrationTestData.SeedDailyMenuAsync(factory, MenuDate, (item.Id, 20));

        using var response = await client.DeleteAsync($"/api/daily-menus/{menu.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        await CampusCanteen.Api.Tests.IntegrationTests.IntegrationTestData.AssertProblemDetailsOrEmptyAsync(response);
        (await IntegrationTestData.ReadDailyMenusAsync(factory)).Should().BeEmpty();
        (await IntegrationTestData.CountDailyMenuEntriesAsync(factory)).Should().Be(0);
        (await IntegrationTestData.ReadMenuItemsAsync(factory)).Should().ContainSingle()
            .Which.Should().BeEquivalentTo(item);
    }

    [Fact]
    public async Task Given_MissingMenu_When_DeletingDailyMenu_Then_ReturnsNotFoundAndKeepsOtherMenus()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        IntegrationTestData.AuthenticateAs(factory, client, UserRole.CanteenAdmin);
        var menu = await IntegrationTestData.SeedDailyMenuAsync(factory, MenuDate);

        using var response = await client.DeleteAsync($"/api/daily-menus/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await response.Content.ReadFromJsonAsync<DeleteDailyMenuResponse>())
            .Should().Be(new DeleteDailyMenuResponse("Daily menu not found."));
        (await IntegrationTestData.ReadDailyMenusAsync(factory)).Should().ContainSingle()
            .Which.Should().BeEquivalentTo(menu);
    }
}
