using System.Net;
using System.Net.Http.Json;
using CampusCanteen.Api.Domain.Auth;
using CampusCanteen.Api.Domain.DailyMenus;
using CampusCanteen.Api.Features.DailyMenus.GetDailyMenuById;
using CampusCanteen.Api.Tests.Infrastructure;
using FluentAssertions;

namespace CampusCanteen.Api.Tests.IntegrationTests.DailyMenus;

public class DuplicateDailyMenuEndpointTests
{
    private static readonly DateOnly SourceDate = new(2026, 12, 10);
    private static readonly DateOnly TargetDate = new(2026, 12, 11);

    [Fact]
    public async Task GivenExistingMenu_WhenDuplicating_ThenReturnsCreatedMenuWithCopiedItemsAndStocks()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        IntegrationTestData.AuthenticateAs(factory, client, UserRole.CanteenAdmin);
        var firstItemId = Guid.NewGuid();
        var secondItemId = Guid.NewGuid();
        var source = await IntegrationTestData.SeedDailyMenuAsync(
            factory,
            SourceDate,
            (firstItemId, 8),
            (secondItemId, 4));

        using var response = await client.PostAsJsonAsync(
            $"/api/v1/daily-menus/{source.Id}/duplicate",
            new { date = TargetDate });

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var body = await response.Content.ReadFromJsonAsync<GetDailyMenuByIdResponse>();
        body.Should().NotBeNull();
        body!.Id.Should().NotBe(source.Id);
        body.Date.Should().Be(TargetDate);
        body.OrderCutoff.Should().Be(IntegrationTestData.Cutoff);
        body.IsPublished.Should().BeFalse();
        body.Entries.Should().HaveCount(2);
        body.Entries.Select(entry => entry.MenuItemId)
            .Should().BeEquivalentTo(new[] { firstItemId, secondItemId });
        body.Entries.Select(entry => entry.InitialStock)
            .Should().BeEquivalentTo(new[] { 8, 4 });
        body.Entries.Select(entry => entry.AvailableStock)
            .Should().BeEquivalentTo(new[] { 8, 4 });
        response.Headers.Location!.OriginalString
            .Should().Be($"/api/v1/daily-menus/{body.Id}");

        var menus = await IntegrationTestData.ReadDailyMenusAsync(factory);
        menus.Should().HaveCount(2);
        menus.Single(menu => menu.Id == source.Id).Entries
            .Select(entry => entry.Id)
            .Should().NotContain(body.Entries.Select(entry => entry.Id));
    }

    [Fact]
    public async Task GivenMissingSourceMenu_WhenDuplicating_ThenReturnsNotFound()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        IntegrationTestData.AuthenticateAs(factory, client, UserRole.CanteenAdmin);

        using var response = await client.PostAsJsonAsync(
            $"/api/v1/daily-menus/{Guid.NewGuid()}/duplicate",
            new { date = TargetDate });

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await IntegrationTestData.ReadDailyMenusAsync(factory)).Should().BeEmpty();
    }

    [Fact]
    public async Task GivenTargetDateAlreadyHasMenu_WhenDuplicating_ThenReturnsConflictAndKeepsBothMenus()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        IntegrationTestData.AuthenticateAs(factory, client, UserRole.CanteenAdmin);
        var source = await IntegrationTestData.SeedDailyMenuAsync(
            factory,
            SourceDate,
            (Guid.NewGuid(), 8));
        await IntegrationTestData.SeedDailyMenuAsync(
            factory,
            TargetDate,
            (Guid.NewGuid(), 2));

        using var response = await client.PostAsJsonAsync(
            $"/api/v1/daily-menus/{source.Id}/duplicate",
            new { date = TargetDate });

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await IntegrationTestData.ReadDailyMenusAsync(factory)).Should().HaveCount(2);
    }

    [Fact]
    public async Task GivenConcurrentRequestsForSameTargetDate_WhenDuplicating_ThenOnlyOneMenuIsCreated()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        IntegrationTestData.AuthenticateAs(factory, client, UserRole.CanteenAdmin);
        var source = await IntegrationTestData.SeedDailyMenuAsync(
            factory,
            SourceDate,
            (Guid.NewGuid(), 8));

        var requests = await Task.WhenAll(Enumerable.Range(0, 2).Select(_ =>
            client.PostAsJsonAsync(
                $"/api/v1/daily-menus/{source.Id}/duplicate",
                new { date = TargetDate })));

        var statuses = requests.Select(response => response.StatusCode).ToArray();
        statuses.Count(status => status == HttpStatusCode.Created).Should().Be(1);
        statuses.Count(status => status == HttpStatusCode.Conflict).Should().Be(1);
        (await IntegrationTestData.ReadDailyMenusAsync(factory)).Should().HaveCount(2);

        foreach (var response in requests)
            response.Dispose();
    }

    [Fact]
    public async Task GivenStudent_WhenDuplicatingMenu_ThenReturnsForbidden()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        IntegrationTestData.AuthenticateAs(factory, client, UserRole.Student);
        var source = await IntegrationTestData.SeedDailyMenuAsync(
            factory,
            SourceDate,
            (Guid.NewGuid(), 8));

        using var response = await client.PostAsJsonAsync(
            $"/api/v1/daily-menus/{source.Id}/duplicate",
            new { date = TargetDate });

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await IntegrationTestData.ReadDailyMenusAsync(factory)).Should().ContainSingle();
    }
}
