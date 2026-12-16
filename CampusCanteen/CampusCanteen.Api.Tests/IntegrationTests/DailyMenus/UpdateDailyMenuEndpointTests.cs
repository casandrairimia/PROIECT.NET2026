using CampusCanteen.Api.Domain.Auth;
using System.Net;
using System.Net.Http.Json;
using CampusCanteen.Api.Features.DailyMenus.UpdateDailyMenu;
using CampusCanteen.Api.Tests.Infrastructure;
using FluentAssertions;

namespace CampusCanteen.Api.Tests.IntegrationTests.DailyMenus;

public class UpdateDailyMenuEndpointTests
{
    private static readonly DateOnly MenuDate = new(2026, 10, 29);
    private static readonly DateOnly NewDate = new(2026, 10, 30);
    private static readonly TimeOnly NewCutoff = new(11, 30);

    [Fact]
    public async Task Given_ExistingMenuAndKnownItems_When_UpdatingDailyMenu_Then_ReturnsOkAndPersistsMenuAndEntries()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        IntegrationTestData.AuthenticateAs(factory, client, UserRole.CanteenAdmin);
        var kept = await IntegrationTestData.SeedMenuItemAsync(factory, "Soup");
        var removed = await IntegrationTestData.SeedMenuItemAsync(factory, "Salad");
        var added = await IntegrationTestData.SeedMenuItemAsync(factory, "Pasta");
        var menu = await IntegrationTestData.SeedDailyMenuAsync(factory, MenuDate, (kept.Id, 20), (removed.Id, 5));
        var keptEntryId = menu.Entries[0].Id;
        var request = new UpdateDailyMenuRequest(NewDate, NewCutoff,
            [new UpdateDailyMenuEntryRequest(kept.Id, 25), new UpdateDailyMenuEntryRequest(added.Id, 10)]);

        using var response = await client.PutAsJsonAsync($"/api/daily-menus/{menu.Id}", request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<UpdateDailyMenuResponse>();
        body.Should().NotBeNull();
        body!.Id.Should().Be(menu.Id);
        body.Date.Should().Be(NewDate);
        body.OrderCutoff.Should().Be(NewCutoff);
        body.IsPublished.Should().BeFalse();
        body.Entries.Should().HaveCount(2);
        body.Entries.Should().ContainEquivalentOf(new UpdateDailyMenuEntryResponse(keptEntryId, kept.Id, 25, 25, 1));
        body.Entries.Should().ContainSingle(entry => entry.MenuItemId == added.Id)
            .Which.Should().BeEquivalentTo(new { InitialStock = 10, AvailableStock = 10, Version = 0L });
        var stored = (await IntegrationTestData.ReadDailyMenusAsync(factory)).Should().ContainSingle().Subject;
        stored.Date.Should().Be(NewDate);
        stored.OrderCutoff.Should().Be(NewCutoff);
        stored.Entries.Should().BeEquivalentTo(body.Entries);
        (await IntegrationTestData.CountDailyMenuEntriesAsync(factory)).Should().Be(2);
    }

    [Fact]
    public async Task Given_MissingMenu_When_UpdatingDailyMenu_Then_ReturnsNotFoundAndStoresNoMenu()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        IntegrationTestData.AuthenticateAs(factory, client, UserRole.CanteenAdmin);
        var item = await IntegrationTestData.SeedMenuItemAsync(factory);
        var request = new UpdateDailyMenuRequest(NewDate, NewCutoff, [new UpdateDailyMenuEntryRequest(item.Id, 10)]);

        using var response = await client.PutAsJsonAsync($"/api/daily-menus/{Guid.NewGuid()}", request);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        await CampusCanteen.Api.Tests.IntegrationTests.IntegrationTestData.AssertProblemDetailsOrEmptyAsync(response);
        (await IntegrationTestData.ReadDailyMenusAsync(factory)).Should().BeEmpty();
    }

    [Fact]
    public async Task Given_NullEntries_When_UpdatingDailyMenu_Then_ReturnsValidationProblemAndKeepsMenu()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        IntegrationTestData.AuthenticateAs(factory, client, UserRole.CanteenAdmin);
        var menu = await IntegrationTestData.SeedDailyMenuAsync(factory, MenuDate);
        var request = new UpdateDailyMenuRequest(NewDate, NewCutoff, null);

        using var response = await client.PutAsJsonAsync($"/api/daily-menus/{menu.Id}", request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemBody>();
        problem!.Status.Should().Be(400);
        problem.Errors.Should().ContainKey("entries").WhoseValue.Should().Equal("Entries are required.");
        (await IntegrationTestData.ReadDailyMenusAsync(factory)).Should().ContainSingle()
            .Which.Should().BeEquivalentTo(menu);
    }

    [Fact]
    public async Task Given_NullEntryInList_When_UpdatingDailyMenu_Then_ReturnsValidationProblemAndKeepsMenu()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        IntegrationTestData.AuthenticateAs(factory, client, UserRole.CanteenAdmin);
        var item = await IntegrationTestData.SeedMenuItemAsync(factory);
        var menu = await IntegrationTestData.SeedDailyMenuAsync(factory, MenuDate, (item.Id, 20));
        var request = new UpdateDailyMenuRequest(NewDate, NewCutoff, [new UpdateDailyMenuEntryRequest(item.Id, 30), null!]);

        using var response = await client.PutAsJsonAsync($"/api/daily-menus/{menu.Id}", request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemBody>();
        problem!.Errors.Should().ContainKey("entries").WhoseValue.Should().Equal("Entries cannot contain null values.");
        (await IntegrationTestData.ReadDailyMenusAsync(factory)).Should().ContainSingle()
            .Which.Should().BeEquivalentTo(menu);
    }

    [Fact]
    public async Task Given_UnknownMenuItem_When_UpdatingDailyMenu_Then_ReturnsFieldValidationProblemAndKeepsMenu()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        IntegrationTestData.AuthenticateAs(factory, client, UserRole.CanteenAdmin);
        var menu = await IntegrationTestData.SeedDailyMenuAsync(factory, MenuDate);
        var unknownId = Guid.NewGuid();
        var request = new UpdateDailyMenuRequest(NewDate, NewCutoff, [new UpdateDailyMenuEntryRequest(unknownId, 10)]);

        using var response = await client.PutAsJsonAsync($"/api/daily-menus/{menu.Id}", request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemBody>();
        problem!.Errors.Should().ContainKey("entries")
            .WhoseValue.Should().Equal($"Menu item {unknownId} does not exist.");
        (await IntegrationTestData.ReadDailyMenusAsync(factory)).Should().ContainSingle()
            .Which.Should().BeEquivalentTo(menu);
    }

    [Fact]
    public async Task Given_NegativeStock_When_UpdatingDailyMenu_Then_ReturnsDomainValidationProblemAndKeepsMenu()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        IntegrationTestData.AuthenticateAs(factory, client, UserRole.CanteenAdmin);
        var item = await IntegrationTestData.SeedMenuItemAsync(factory);
        var menu = await IntegrationTestData.SeedDailyMenuAsync(factory, MenuDate, (item.Id, 20));
        var request = new UpdateDailyMenuRequest(NewDate, NewCutoff, [new UpdateDailyMenuEntryRequest(item.Id, -1)]);

        using var response = await client.PutAsJsonAsync($"/api/daily-menus/{menu.Id}", request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemBody>();
        problem!.Errors.Should().ContainKey("dailyMenu").WhoseValue.Should().Equal("Stock cannot be negative.");
        (await IntegrationTestData.ReadDailyMenusAsync(factory)).Should().ContainSingle()
            .Which.Should().BeEquivalentTo(menu);
    }

    [Fact]
    public async Task Given_DuplicateMenuItem_When_UpdatingDailyMenu_Then_ReturnsConflictAndKeepsMenu()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        IntegrationTestData.AuthenticateAs(factory, client, UserRole.CanteenAdmin);
        var item = await IntegrationTestData.SeedMenuItemAsync(factory);
        var menu = await IntegrationTestData.SeedDailyMenuAsync(factory, MenuDate, (item.Id, 20));
        var request = new UpdateDailyMenuRequest(NewDate, NewCutoff,
            [new UpdateDailyMenuEntryRequest(item.Id, 10), new UpdateDailyMenuEntryRequest(item.Id, 15)]);

        using var response = await client.PutAsJsonAsync($"/api/daily-menus/{menu.Id}", request);

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await response.Content.ReadFromJsonAsync<string>())
            .Should().Be("The same menu item appears more than once.");
        (await IntegrationTestData.ReadDailyMenusAsync(factory)).Should().ContainSingle()
            .Which.Should().BeEquivalentTo(menu);
    }
}
