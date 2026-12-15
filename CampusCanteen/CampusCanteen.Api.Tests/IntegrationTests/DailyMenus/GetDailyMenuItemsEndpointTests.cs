using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using CampusCanteen.Api.Domain.Auth;
using CampusCanteen.Api.Domain.DailyMenus;
using CampusCanteen.Api.Domain.MenuItems;
using CampusCanteen.Api.Features.DailyMenus.GetDailyMenuItems;
using CampusCanteen.Api.Infrastructure.Persistence;
using CampusCanteen.Api.Tests.Infrastructure;
using CampusCanteen.Api.Tests.IntegrationTests;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Xunit.Abstractions;

namespace CampusCanteen.Api.Tests.IntegrationTests.DailyMenus;

public sealed class GetDailyMenuItemsEndpointTests(ITestOutputHelper output)
{
    [Fact]
    public async Task Given_CombinedFilters_When_GettingMenuItems_Then_ReturnsMatchingDetailsAndStock()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        var soup = await CreateItemAsync(factory, "Carrot Soup", ["Carrot", "Celery"], ["Celery"], 10m);
        var salad = await CreateItemAsync(factory, "Carrot Salad", ["Carrot", "Lettuce"], [], 8m);
        var unavailable = await CreateItemAsync(factory, "Carrot Bowl", ["Carrot"], [], 9m);
        var menu = await CreateMenuAsync(factory, (soup, 3), (salad, 4), (unavailable, 0));

        using var response = await client.GetAsync(
            $"/api/v2/daily-menus/{menu.Id}/items?search=carrot&availableOnly=true&excludeAllergen=celery&pageSize=10");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = (await response.Content.ReadFromJsonAsync<GetDailyMenuItemsResponse>())!;
        body.TotalCount.Should().Be(1);
        body.TotalPages.Should().Be(1);
        body.Items.Should().ContainSingle(item =>
            item.Id == salad.Id &&
            item.EntryId == menu.Entries.Single(entry => entry.MenuItemId == salad.Id).Id &&
            item.Name == "Carrot Salad" && item.Price == 8m &&
            item.Description == "Test dish" && item.InitialStock == 4 && item.AvailableStock == 4 &&
            item.Ingredients.SequenceEqual(new[] { "Carrot", "Lettuce" }) && item.Allergens.Count == 0 &&
            item.ImageUrl == "https://images.example.test/dish.jpg");
    }

    [Fact]
    public async Task Given_EmptyPageOrExhaustedStock_When_Filtering_Then_ReturnsEmptyPageMetadata()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        var item = await CreateItemAsync(factory, "Sold out", ["Rice"], [], 6m);
        var menu = await CreateMenuAsync(factory, (item, 0));

        using var exhausted = await client.GetAsync($"/api/v2/daily-menus/{menu.Id}/items?availableOnly=true");
        using var allItems = await client.GetAsync($"/api/v2/daily-menus/{menu.Id}/items");
        using var emptyPage = await client.GetAsync($"/api/v2/daily-menus/{menu.Id}/items?page=8&pageSize=1");
        using var maxPage = await client.GetAsync(
            $"/api/v2/daily-menus/{menu.Id}/items?page={int.MaxValue}&pageSize=20");

        exhausted.StatusCode.Should().Be(HttpStatusCode.OK);
        var exhaustedBody = (await exhausted.Content.ReadFromJsonAsync<GetDailyMenuItemsResponse>())!;
        exhaustedBody.TotalCount.Should().Be(0);
        exhaustedBody.Items.Should().BeEmpty();
        var allItemsBody = (await allItems.Content.ReadFromJsonAsync<GetDailyMenuItemsResponse>())!;
        allItemsBody.Items.Should().ContainSingle(catalogItem =>
            catalogItem.Id == item.Id && catalogItem.AvailableStock == 0);
        emptyPage.StatusCode.Should().Be(HttpStatusCode.OK);
        var emptyPageBody = (await emptyPage.Content.ReadFromJsonAsync<GetDailyMenuItemsResponse>())!;
        emptyPageBody.TotalCount.Should().Be(1);
        emptyPageBody.Items.Should().BeEmpty();
        emptyPageBody.Page.Should().Be(8);
        maxPage.StatusCode.Should().Be(HttpStatusCode.OK);
        var maxPageBody = (await maxPage.Content.ReadFromJsonAsync<GetDailyMenuItemsResponse>())!;
        maxPageBody.TotalCount.Should().Be(1);
        maxPageBody.Items.Should().BeEmpty();
        maxPageBody.Page.Should().Be(int.MaxValue);
    }

    [Theory]
    [InlineData("page=0")]
    [InlineData("pageSize=101")]
    [InlineData("search=" + "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa")]
    public async Task Given_InvalidQuery_When_GettingMenuItems_Then_ReturnsBadRequest(string query)
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        var menu = await CreateMenuAsync(factory);

        using var response = await client.GetAsync($"/api/v2/daily-menus/{menu.Id}/items?{query}");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Given_UnknownMenu_When_GettingMenuItems_Then_ReturnsNotFound()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync($"/api/v2/daily-menus/{Guid.NewGuid()}/items");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Given_DraftMenu_When_GettingCatalog_Then_OnlyAdminCanReadIt()
    {
        using var factory = new SqliteWebApplicationFactory();
        var item = await CreateItemAsync(factory, "Draft dish", ["Rice"], [], 6m);
        var draft = DailyMenu.Create(new DateOnly(2026, 12, 1), new TimeOnly(10, 0)).Value;
        draft.AddEntry(DailyMenuEntry.Create(item.Id, 5).Value);
        var db = factory.CreateScopedService<CampusCanteenDbContext>();
        db.DailyMenus.Add(draft);
        await db.SaveChangesAsync();

        using var anonymousClient = factory.CreateClient();
        using var studentClient = factory.CreateClient();
        using var adminClient = factory.CreateClient();
        IntegrationTestData.AuthenticateAs(factory, studentClient, UserRole.Student);
        IntegrationTestData.AuthenticateAs(factory, adminClient, UserRole.CanteenAdmin);

        using var anonymousResponse = await anonymousClient.GetAsync($"/api/v2/daily-menus/{draft.Id}/items");
        using var studentResponse = await studentClient.GetAsync($"/api/v2/daily-menus/{draft.Id}/items");
        using var adminResponse = await adminClient.GetAsync($"/api/v2/daily-menus/{draft.Id}/items");

        anonymousResponse.StatusCode.Should().Be(HttpStatusCode.NotFound);
        studentResponse.StatusCode.Should().Be(HttpStatusCode.NotFound);
        adminResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await adminResponse.Content.ReadFromJsonAsync<GetDailyMenuItemsResponse>();
        body!.Items.Should().ContainSingle(entry => entry.Id == item.Id);
    }

    [Fact]
    public async Task Given_RomanianDiacritics_When_SearchingAndFiltering_Then_MatchesWithoutDiacritics()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        var dish = await CreateItemAsync(factory, "Șnițel cu țelină", ["Carne", "Țelină"], ["Țelină"], 18m);
        var menu = await CreateMenuAsync(factory, (dish, 2));

        using var searchResponse = await client.GetAsync(
            $"/api/v2/daily-menus/{menu.Id}/items?search=snitel");
        using var allergenResponse = await client.GetAsync(
            $"/api/v2/daily-menus/{menu.Id}/items?excludeAllergen=TELINA");

        searchResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var searchBody = (await searchResponse.Content.ReadFromJsonAsync<GetDailyMenuItemsResponse>())!;
        searchBody.Items.Should().ContainSingle(item => item.Id == dish.Id);
        allergenResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var allergenBody = (await allergenResponse.Content.ReadFromJsonAsync<GetDailyMenuItemsResponse>())!;
        allergenBody.TotalCount.Should().Be(0);
        allergenBody.Items.Should().BeEmpty();
    }

    [Theory]
    [InlineData(" Gluten ", "gluten")]
    [InlineData("\tȚELINĂ\n", " telina ")]
    public async Task Given_AllergenWithSurroundingWhitespace_When_Filtering_Then_ExcludesDish(
        string storedAllergen, string excludedAllergen)
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        var allergenic = await CreateItemAsync(factory, "Soup", ["Vegetables"], [storedAllergen], 10m);
        var safe = await CreateItemAsync(factory, "Salad", ["Lettuce"], [], 8m);
        var menu = await CreateMenuAsync(factory, (allergenic, 3), (safe, 4));

        using var response = await client.GetAsync(
            $"/api/v2/daily-menus/{menu.Id}/items?excludeAllergen={Uri.EscapeDataString(excludedAllergen)}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = (await response.Content.ReadFromJsonAsync<GetDailyMenuItemsResponse>())!;
        body.TotalCount.Should().Be(1);
        body.Items.Should().ContainSingle(item => item.Id == safe.Id);
    }

    [Fact]
    public async Task Given_LargeMenu_When_ComparingCatalogRequests_Then_UsesOneRequestInsteadOfOnePerDish()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        var dishes = Enumerable.Range(1, 100)
            .Select(index => MenuItem.Create($"Dish {index:D3}", $"Description {index}", index + 1m,
                [$"Ingredient {index}"], []).Value)
            .ToArray();
        var menu = DailyMenu.Create(new DateOnly(2026, 12, 1), new TimeOnly(10, 0)).Value;
        foreach (var dish in dishes)
            menu.AddEntry(DailyMenuEntry.Create(dish.Id, 10).Value);
        menu.Publish();
        var db = factory.CreateScopedService<CampusCanteenDbContext>();
        db.MenuItems.AddRange(dishes);
        db.DailyMenus.Add(menu);
        await db.SaveChangesAsync();

        var baselineTimer = Stopwatch.StartNew();
        using (var menuResponse = await client.GetAsync($"/api/daily-menus/{menu.Id}"))
        {
            menuResponse.EnsureSuccessStatusCode();
            foreach (var dish in dishes)
            {
                using var itemResponse = await client.GetAsync($"/api/menu-items/{dish.Id}");
                itemResponse.EnsureSuccessStatusCode();
            }
        }
        baselineTimer.Stop();

        var catalogTimer = Stopwatch.StartNew();
        using var catalogResponse = await client.GetAsync($"/api/v2/daily-menus/{menu.Id}/items?pageSize=100");
        catalogTimer.Stop();
        catalogResponse.EnsureSuccessStatusCode();
        var body = (await catalogResponse.Content.ReadFromJsonAsync<GetDailyMenuItemsResponse>())!;

        body.TotalCount.Should().Be(100);
        output.WriteLine("Baseline: 101 HTTP requests, {0} ms", baselineTimer.Elapsed.TotalMilliseconds);
        output.WriteLine("Catalog: 1 HTTP request, {0} ms", catalogTimer.Elapsed.TotalMilliseconds);
    }

    private static async Task<MenuItem> CreateItemAsync(
        SqliteWebApplicationFactory factory,
        string name,
        string[] ingredients,
        string[] allergens,
        decimal price)
    {
        var item = MenuItem.Create(name, "Test dish", price, ingredients, allergens,
            "https://images.example.test/dish.jpg").Value;
        var db = factory.CreateScopedService<CampusCanteenDbContext>();
        db.MenuItems.Add(item);
        await db.SaveChangesAsync();
        return item;
    }

    private static async Task<DailyMenu> CreateMenuAsync(
        SqliteWebApplicationFactory factory,
        params (MenuItem Item, int Stock)[] items)
    {
        var menu = DailyMenu.Create(new DateOnly(2026, 12, 1), new TimeOnly(10, 0)).Value;
        foreach (var (item, stock) in items)
            menu.AddEntry(DailyMenuEntry.Create(item.Id, stock).Value);
        if (menu.Entries.Count > 0)
            menu.Publish();
        var db = factory.CreateScopedService<CampusCanteenDbContext>();
        db.DailyMenus.Add(menu);
        await db.SaveChangesAsync();
        return menu;
    }
}
