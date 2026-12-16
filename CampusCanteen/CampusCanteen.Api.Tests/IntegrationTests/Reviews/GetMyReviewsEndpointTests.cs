using System.Net;
using System.Net.Http.Json;
using CampusCanteen.Api.Domain.Auth;
using CampusCanteen.Api.Features.Reviews.GetMyReviews;
using CampusCanteen.Api.Tests.Infrastructure;
using FluentAssertions;

namespace CampusCanteen.Api.Tests.IntegrationTests.Reviews;

public sealed class GetMyReviewsEndpointTests
{
    private const string Route = "/api/v1/reviews/mine";
    private static readonly DateTimeOffset Now = IntegrationTestData.OrderNow;

    [Fact]
    public async Task Given_ReviewsOfSeveralStudents_When_GettingMine_Then_ReturnsOnlyOwnNewestFirst()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        var studentId = Guid.NewGuid();
        var soup = await IntegrationTestData.SeedMenuItemAsync(factory);
        var pasta = await IntegrationTestData.SeedMenuItemAsync(factory, "Pasta");
        var older = await IntegrationTestData.SeedReviewAsync(factory, studentId, soup.Id, 4, "Bun", Now);
        var newer = await IntegrationTestData.SeedReviewAsync(factory, studentId, pasta.Id, 2, null, Now.AddMinutes(1));
        await IntegrationTestData.SeedReviewAsync(factory, Guid.NewGuid(), soup.Id, 1, null, Now);
        IntegrationTestData.AuthenticateAs(factory, client, studentId);
        var before = await IntegrationTestData.ReadReviewsAsync(factory);

        using var response = await client.GetAsync(Route);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadFromJsonAsync<GetMyReviewsResponse>())!.Items.Should().Equal(
            new MyReviewResponse(newer.Id, pasta.Id, 2, null, Now.AddMinutes(1)),
            new MyReviewResponse(older.Id, soup.Id, 4, "Bun", Now));
        (await IntegrationTestData.ReadReviewsAsync(factory)).Should().BeEquivalentTo(before);
    }

    [Fact]
    public async Task Given_NoReviews_When_GettingMine_Then_ReturnsEmptyList()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        IntegrationTestData.AuthenticateAs(factory, client, Guid.NewGuid());

        using var response = await client.GetAsync(Route);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadFromJsonAsync<GetMyReviewsResponse>())!.Items.Should().BeEmpty();
        (await IntegrationTestData.ReadReviewsAsync(factory)).Should().BeEmpty();
    }

    [Fact]
    public async Task Given_NoToken_When_GettingMine_Then_ReturnsUnauthorized()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(Route);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        await IntegrationTestData.AssertProblemDetailsOrEmptyAsync(response);
        (await IntegrationTestData.ReadReviewsAsync(factory)).Should().BeEmpty();
    }

    [Fact]
    public async Task Given_KitchenStaff_When_GettingMine_Then_ReturnsForbidden()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        IntegrationTestData.AuthenticateAs(factory, client, UserRole.KitchenStaff);

        using var response = await client.GetAsync(Route);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        await IntegrationTestData.AssertProblemDetailsOrEmptyAsync(response);
        (await IntegrationTestData.ReadReviewsAsync(factory)).Should().BeEmpty();
    }
}
