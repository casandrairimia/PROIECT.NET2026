using System.Net;
using System.Net.Http.Json;
using CampusCanteen.Api.Features.Reviews.GetMenuItemReviews;
using CampusCanteen.Api.Tests.Infrastructure;
using FluentAssertions;

namespace CampusCanteen.Api.Tests.IntegrationTests.Reviews;

public sealed class GetMenuItemReviewsEndpointTests
{
    private static readonly DateTimeOffset Now = IntegrationTestData.OrderNow;

    [Theory]
    [InlineData(1, 5, "Excelent")]
    [InlineData(2, 4, null)]
    [InlineData(3, 1, "Rece")]
    public async Task Given_Reviews_When_GettingPageAnonymously_Then_ReturnsNewestFirstWithOverallAverage(
        int page, int rating, string? comment)
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        var item = await IntegrationTestData.SeedMenuItemAsync(factory);
        var other = await IntegrationTestData.SeedMenuItemAsync(factory, "Pasta");
        await IntegrationTestData.SeedReviewAsync(factory, Guid.NewGuid(), item.Id, 4, null, Now.AddMinutes(1));
        await IntegrationTestData.SeedReviewAsync(factory, Guid.NewGuid(), item.Id, 5, "Excelent", Now.AddMinutes(2));
        await IntegrationTestData.SeedReviewAsync(factory, Guid.NewGuid(), item.Id, 1, "Rece", Now);
        await IntegrationTestData.SeedReviewAsync(factory, Guid.NewGuid(), other.Id, 2, null, Now.AddMinutes(3));
        var before = await IntegrationTestData.ReadReviewsAsync(factory);

        using var response = await client.GetAsync($"{Route(item.Id)}?page={page}&pageSize=1");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync()).Should().NotContainEquivalentOf("studentId");
        var body = (await response.Content.ReadFromJsonAsync<GetMenuItemReviewsResponse>())!;
        body.Items.Should().ContainSingle().Which.Should().BeEquivalentTo(new { Rating = rating, Comment = comment });
        body.AverageRating.Should().BeApproximately(10d / 3, 0.0001);
        body.TotalCount.Should().Be(3);
        body.Page.Should().Be(page);
        body.PageSize.Should().Be(1);
        (await IntegrationTestData.ReadReviewsAsync(factory)).Should().BeEquivalentTo(before);
    }

    [Fact]
    public async Task Given_NoReviews_When_Getting_Then_ReturnsEmptyDefaultPageWithoutAverage()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        var item = await IntegrationTestData.SeedMenuItemAsync(factory);

        using var response = await client.GetAsync(Route(item.Id));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadFromJsonAsync<GetMenuItemReviewsResponse>())
            .Should().BeEquivalentTo(new GetMenuItemReviewsResponse([], null, 0, 1, 10));
        (await IntegrationTestData.ReadReviewsAsync(factory)).Should().BeEmpty();
    }

    [Theory]
    [InlineData("page=0")]
    [InlineData("pageSize=0")]
    [InlineData("pageSize=101")]
    public async Task Given_InvalidPagination_When_Getting_Then_ReturnsBadRequestWithoutChanges(string query)
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        var item = await IntegrationTestData.SeedMenuItemAsync(factory);
        var existing = await IntegrationTestData.SeedReviewAsync(factory, Guid.NewGuid(), item.Id, 4, null, Now);

        using var response = await client.GetAsync($"{Route(item.Id)}?{query}");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.Content.ReadFromJsonAsync<string>())
            .Should().Be("Pagina trebuie să fie pozitivă, iar dimensiunea ei între 1 și 100.");
        (await IntegrationTestData.ReadReviewsAsync(factory)).Should().BeEquivalentTo([existing]);
    }

    [Fact]
    public async Task Given_UnknownDish_When_Getting_Then_ReturnsNotFound()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(Route(Guid.NewGuid()));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        await IntegrationTestData.AssertProblemDetailsOrEmptyAsync(response);
        (await IntegrationTestData.ReadReviewsAsync(factory)).Should().BeEmpty();
    }

    private static string Route(Guid menuItemId) => $"/api/v1/menu-items/{menuItemId}/reviews";
}
