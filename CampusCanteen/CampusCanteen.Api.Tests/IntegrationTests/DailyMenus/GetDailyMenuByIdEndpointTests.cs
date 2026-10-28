using System.Net;
using System.Net.Http.Json;
using CampusCanteen.Api.Features.DailyMenus.GetDailyMenuById;
using CampusCanteen.Api.Tests.Infrastructure;
using FluentAssertions;

namespace CampusCanteen.Api.Tests.IntegrationTests.DailyMenus;

public class GetDailyMenuByIdEndpointTests
{
    private static readonly DateOnly MenuDate = new(2026, 10, 29);

    [Fact]
    public async Task Given_ExistingMenuWithEntry_When_GettingDailyMenuById_Then_ReturnsMenuAndKeepsDatabase()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        var item = await IntegrationTestData.SeedMenuItemAsync(factory);
        var menu = await IntegrationTestData.SeedDailyMenuAsync(factory, MenuDate, (item.Id, 20));

        using var response = await client.GetAsync($"/api/daily-menus/{menu.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<GetDailyMenuByIdResponse>();
        body.Should().NotBeNull();
        body!.Id.Should().Be(menu.Id);
        body.Date.Should().Be(MenuDate);
        body.OrderCutoff.Should().Be(IntegrationTestData.Cutoff);
        body.IsPublished.Should().BeFalse();
        body.Entries.Should().Equal(new DailyMenuEntryResponse(menu.Entries[0].Id, item.Id, 20, 20, 0));
        (await IntegrationTestData.ReadDailyMenusAsync(factory)).Should().ContainSingle()
            .Which.Should().BeEquivalentTo(menu);
    }

    [Fact]
    public async Task Given_MissingMenu_When_GettingDailyMenuById_Then_ReturnsNotFoundAndKeepsDatabase()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        var menu = await IntegrationTestData.SeedDailyMenuAsync(factory, MenuDate);

        using var response = await client.GetAsync($"/api/daily-menus/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await response.Content.ReadAsStringAsync()).Should().BeEmpty();
        (await IntegrationTestData.ReadDailyMenusAsync(factory)).Should().ContainSingle()
            .Which.Should().BeEquivalentTo(menu);
    }

    [Fact]
    public async Task Given_EmptyId_When_GettingDailyMenuById_Then_ReturnsBadRequestAndKeepsDatabase()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        var menu = await IntegrationTestData.SeedDailyMenuAsync(factory, MenuDate);

        using var response = await client.GetAsync($"/api/daily-menus/{Guid.Empty}");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.Content.ReadFromJsonAsync<string>()).Should().Be("Daily menu ID cannot be empty.");
        (await IntegrationTestData.ReadDailyMenusAsync(factory)).Should().ContainSingle()
            .Which.Should().BeEquivalentTo(menu);
    }
}
