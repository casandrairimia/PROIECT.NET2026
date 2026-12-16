using System.Net;
using System.Net.Http.Json;
using CampusCanteen.Api.Domain.Auth;
using CampusCanteen.Api.Features.DailyMenus.GetDailyMenus;
using CampusCanteen.Api.Tests.Infrastructure;
using CampusCanteen.Api.Tests.IntegrationTests;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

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
        IntegrationTestData.AuthenticateAs(factory, client, UserRole.CanteenAdmin);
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

    [Fact]
    public async Task GivenPublishedAndDraftMenus_WhenListing_ThenPublicAndStudentSeePublishedOnlyAndAdminSeesBoth()
    {
        using var factory = new SqliteWebApplicationFactory();
        var item = await IntegrationTestData.SeedMenuItemAsync(factory);
        var published = await IntegrationTestData.SeedDailyMenuAsync(
            factory, new DateOnly(2026, 10, 29), (item.Id, 10));
        await PublishMenuAsync(factory, published.Id);
        var draft = await IntegrationTestData.SeedDailyMenuAsync(
            factory, new DateOnly(2026, 10, 30), (item.Id, 5));

        using var anonymousClient = factory.CreateClient();
        using var studentClient = factory.CreateClient();
        using var adminClient = factory.CreateClient();
        IntegrationTestData.AuthenticateAs(factory, studentClient, UserRole.Student);
        IntegrationTestData.AuthenticateAs(factory, adminClient, UserRole.CanteenAdmin);

        using var anonymousResponse = await anonymousClient.GetAsync("/api/v1/daily-menus");
        using var studentResponse = await studentClient.GetAsync("/api/v1/daily-menus");
        using var adminResponse = await adminClient.GetAsync("/api/v1/daily-menus");

        var anonymousMenus = await anonymousResponse.Content.ReadFromJsonAsync<List<GetDailyMenusResponse>>();
        var studentMenus = await studentResponse.Content.ReadFromJsonAsync<List<GetDailyMenusResponse>>();
        var adminMenus = await adminResponse.Content.ReadFromJsonAsync<List<GetDailyMenusResponse>>();
        anonymousResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        studentResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        adminResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        anonymousMenus!.Select(menu => menu.Id).Should().Equal(published.Id);
        studentMenus!.Select(menu => menu.Id).Should().Equal(published.Id);
        adminMenus!.Select(menu => menu.Id).Should().Contain(published.Id).And.Contain(draft.Id);
    }

    private static async Task PublishMenuAsync(SqliteWebApplicationFactory factory, Guid menuId)
    {
        var db = factory.CreateScopedService<CampusCanteen.Api.Infrastructure.Persistence.CampusCanteenDbContext>();
        var menu = await db.DailyMenus.Include(value => value.Entries).SingleAsync(value => value.Id == menuId);
        menu.Publish();
        await db.SaveChangesAsync();
    }
}
