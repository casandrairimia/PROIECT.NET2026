using System.Net;
using System.Net.Http.Json;
using CampusCanteen.Api.Features.DailyMenus.GetDailyMenus;
using CampusCanteen.Api.Tests.Infrastructure;
using FluentAssertions;

namespace CampusCanteen.Api.Tests.IntegrationTests.DailyMenus;

public class GetDailyMenusEndpointTests
{
    [Fact]
    public async Task Given_NoMenus_When_GettingDailyMenus_Then_ReturnsEmptyListAndKeepsDatabaseEmpty()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/api/daily-menus");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync()).Should().Be("[]");
        (await IntegrationTestData.ReadDailyMenusAsync(factory)).Should().BeEmpty();
    }

    [Fact]
    public async Task Given_SeveralMenus_When_GettingDailyMenus_Then_ReturnsMenusOrderedByDateAndKeepsDatabase()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        var item = await IntegrationTestData.SeedMenuItemAsync(factory);
        var later = await IntegrationTestData.SeedDailyMenuAsync(factory, new DateOnly(2026, 10, 30));
        var earlier = await IntegrationTestData.SeedDailyMenuAsync(factory, new DateOnly(2026, 10, 29), (item.Id, 20));

        using var response = await client.GetAsync("/api/daily-menus");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<List<GetDailyMenusResponse>>();
        body.Should().NotBeNull();
        body!.Select(menu => menu.Id).Should().Equal(earlier.Id, later.Id);
        body[0].Date.Should().Be(new DateOnly(2026, 10, 29));
        body[0].OrderCutoff.Should().Be(IntegrationTestData.Cutoff);
        body[0].IsPublished.Should().BeFalse();
        body[0].Entries.Should().Equal(new GetDailyMenusEntryResponse(earlier.Entries[0].Id, item.Id, 20, 20, 0));
        body[1].Entries.Should().BeEmpty();
        (await IntegrationTestData.ReadDailyMenusAsync(factory)).Should().BeEquivalentTo([earlier, later]);
    }
}
