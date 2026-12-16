using System.Net;
using System.Net.Http.Json;
using CampusCanteen.Api.Domain.Auth;
using CampusCanteen.Api.Features.DailyMenus.GetDailyMenuById;
using CampusCanteen.Api.Infrastructure.Persistence;
using CampusCanteen.Api.Tests.Infrastructure;
using CampusCanteen.Api.Tests.IntegrationTests;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace CampusCanteen.Api.Tests.IntegrationTests.DailyMenus;

public class GetDailyMenuByIdEndpointTests
{
    private static readonly DateOnly MenuDate = new(2026, 10, 29);

    [Fact]
    public async Task Given_ExistingMenuWithEntry_When_GettingDailyMenuById_Then_ReturnsMenuAndKeepsDatabase()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        IntegrationTestData.AuthenticateAs(factory, client, UserRole.CanteenAdmin);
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
        await CampusCanteen.Api.Tests.IntegrationTests.IntegrationTestData.AssertProblemDetailsOrEmptyAsync(response);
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

    [Fact]
    public async Task Given_DraftMenu_When_ReadById_Then_AnonymousAndStudentGetNotFoundButAdminGetsMenu()
    {
        using var factory = new SqliteWebApplicationFactory();
        var item = await IntegrationTestData.SeedMenuItemAsync(factory);
        var draft = await IntegrationTestData.SeedDailyMenuAsync(factory, MenuDate, (item.Id, 5));
        using var anonymousClient = factory.CreateClient();
        using var studentClient = factory.CreateClient();
        using var adminClient = factory.CreateClient();
        IntegrationTestData.AuthenticateAs(factory, studentClient, UserRole.Student);
        IntegrationTestData.AuthenticateAs(factory, adminClient, UserRole.CanteenAdmin);

        using var anonymousResponse = await anonymousClient.GetAsync($"/api/v1/daily-menus/{draft.Id}");
        using var studentResponse = await studentClient.GetAsync($"/api/v1/daily-menus/{draft.Id}");
        using var adminResponse = await adminClient.GetAsync($"/api/v1/daily-menus/{draft.Id}");

        anonymousResponse.StatusCode.Should().Be(HttpStatusCode.NotFound);
        studentResponse.StatusCode.Should().Be(HttpStatusCode.NotFound);
        adminResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await adminResponse.Content.ReadFromJsonAsync<GetDailyMenuByIdResponse>();
        body!.Id.Should().Be(draft.Id);
        body.IsPublished.Should().BeFalse();
    }
}
