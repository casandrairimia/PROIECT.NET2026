using System.Net;
using System.Net.Http.Json;
using CampusCanteen.Api.Domain.Auth;
using CampusCanteen.Api.Domain.Orders;
using CampusCanteen.Api.Features.Reviews.CreateReview;
using CampusCanteen.Api.Tests.Fakes;
using CampusCanteen.Api.Tests.Infrastructure;
using FluentAssertions;

namespace CampusCanteen.Api.Tests.IntegrationTests.Reviews;

public sealed class CreateReviewEndpointTests
{
    private const string NotEligible = "Poți evalua doar preparatele din comenzile pe care le-ai ridicat.";
    private const string AlreadyReviewed = "Ai evaluat deja acest preparat.";
    private static readonly DateTimeOffset Now = IntegrationTestData.OrderNow.AddHours(5);

    [Fact]
    public async Task Given_PickedUpDish_When_Reviewing_Then_ReturnsCreatedAndPersistsReviewForTokenStudent()
    {
        using var factory = new SqliteWebApplicationFactory(new ManualTimeProvider(Now));
        using var client = factory.CreateClient();
        var (studentId, menuItemId) = await IntegrationTestData.SeedOrderedDishAsync(factory, OrderStatus.PickedUp);
        IntegrationTestData.AuthenticateAs(factory, client, studentId);

        using var response = await client.PostAsJsonAsync(Route(menuItemId),
            new { rating = 4, comment = " Foarte bună ", studentId = Guid.NewGuid() });

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        response.Headers.Location!.OriginalString.Should().Be(Route(menuItemId));
        var stored = (await IntegrationTestData.ReadReviewsAsync(factory)).Should().ContainSingle().Subject;
        stored.Should().BeEquivalentTo(new
        {
            StudentId = studentId, MenuItemId = menuItemId, Rating = 4, Comment = "Foarte bună", CreatedAt = Now
        });
        (await response.Content.ReadFromJsonAsync<CreateReviewResponse>())
            .Should().Be(new CreateReviewResponse(stored.Id, menuItemId, 4, "Foarte bună", Now));
    }

    [Theory]
    [InlineData(OrderStatus.Placed)]
    [InlineData(OrderStatus.Ready)]
    [InlineData(OrderStatus.Cancelled)]
    [InlineData(OrderStatus.NoShow)]
    public async Task Given_OrderNotPickedUp_When_Reviewing_Then_ReturnsConflictWithoutStoring(OrderStatus status)
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        var (studentId, menuItemId) = await IntegrationTestData.SeedOrderedDishAsync(factory, status);
        IntegrationTestData.AuthenticateAs(factory, client, studentId);

        using var response = await client.PostAsJsonAsync(Route(menuItemId), new CreateReviewRequest(5));

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await response.Content.ReadFromJsonAsync<string>()).Should().Be(NotEligible);
        (await IntegrationTestData.ReadReviewsAsync(factory)).Should().BeEmpty();
    }

    [Fact]
    public async Task Given_DishPickedUpByAnotherStudent_When_Reviewing_Then_ReturnsConflictWithoutStoring()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        var (_, menuItemId) = await IntegrationTestData.SeedOrderedDishAsync(factory, OrderStatus.PickedUp);
        IntegrationTestData.AuthenticateAs(factory, client, Guid.NewGuid());

        using var response = await client.PostAsJsonAsync(Route(menuItemId), new CreateReviewRequest(5));

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await response.Content.ReadFromJsonAsync<string>()).Should().Be(NotEligible);
        (await IntegrationTestData.ReadReviewsAsync(factory)).Should().BeEmpty();
    }

    [Fact]
    public async Task Given_OnlyAnotherDishPickedUp_When_Reviewing_Then_ReturnsConflictWithoutStoring()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        var (studentId, _) = await IntegrationTestData.SeedOrderedDishAsync(factory, OrderStatus.PickedUp);
        var otherDish = await IntegrationTestData.SeedMenuItemAsync(factory, "Pasta");
        IntegrationTestData.AuthenticateAs(factory, client, studentId);

        using var response = await client.PostAsJsonAsync(Route(otherDish.Id), new CreateReviewRequest(5));

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await response.Content.ReadFromJsonAsync<string>()).Should().Be(NotEligible);
        (await IntegrationTestData.ReadReviewsAsync(factory)).Should().BeEmpty();
    }

    [Fact]
    public async Task Given_ExistingReview_When_ReviewingAgain_Then_ReturnsConflictAndKeepsOriginal()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        var (studentId, menuItemId) = await IntegrationTestData.SeedOrderedDishAsync(factory, OrderStatus.PickedUp);
        var existing = await IntegrationTestData.SeedReviewAsync(factory, studentId, menuItemId, 2, "Rece", Now);
        IntegrationTestData.AuthenticateAs(factory, client, studentId);

        using var response = await client.PostAsJsonAsync(Route(menuItemId), new CreateReviewRequest(5));

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await response.Content.ReadFromJsonAsync<string>()).Should().Be(AlreadyReviewed);
        (await IntegrationTestData.ReadReviewsAsync(factory)).Should().BeEquivalentTo([existing]);
    }

    [Fact]
    public async Task Given_SimultaneousRequests_When_Reviewing_Then_StoresOneAndReturnsConflictForTheRest()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        var (studentId, menuItemId) = await IntegrationTestData.SeedOrderedDishAsync(factory, OrderStatus.PickedUp);
        IntegrationTestData.AuthenticateAs(factory, client, studentId);

        var responses = await Task.WhenAll(Enumerable.Range(0, 5)
            .Select(_ => client.PostAsJsonAsync(Route(menuItemId), new CreateReviewRequest(5))));

        responses.Select(response => response.StatusCode).Should().BeEquivalentTo(
        [
            HttpStatusCode.Created, HttpStatusCode.Conflict, HttpStatusCode.Conflict,
            HttpStatusCode.Conflict, HttpStatusCode.Conflict
        ]);
        (await IntegrationTestData.ReadReviewsAsync(factory)).Should().ContainSingle();
    }

    [Theory]
    [InlineData(0, 0, "Nota trebuie să fie între 1 și 5.")]
    [InlineData(6, 0, "Nota trebuie să fie între 1 și 5.")]
    [InlineData(5, 501, "Comentariul poate avea cel mult 500 de caractere.")]
    public async Task Given_InvalidData_When_Reviewing_Then_ReturnsBadRequestWithoutStoring(
        int rating, int commentLength, string message)
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        var (studentId, menuItemId) = await IntegrationTestData.SeedOrderedDishAsync(factory, OrderStatus.PickedUp);
        IntegrationTestData.AuthenticateAs(factory, client, studentId);

        using var response = await client.PostAsJsonAsync(Route(menuItemId),
            new CreateReviewRequest(rating, new string('a', commentLength)));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.Content.ReadFromJsonAsync<string>()).Should().Be(message);
        (await IntegrationTestData.ReadReviewsAsync(factory)).Should().BeEmpty();
    }

    [Fact]
    public async Task Given_UnknownDish_When_Reviewing_Then_ReturnsNotFoundWithoutStoring()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        IntegrationTestData.AuthenticateAs(factory, client, Guid.NewGuid());

        using var response = await client.PostAsJsonAsync(Route(Guid.NewGuid()), new CreateReviewRequest(5));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await response.Content.ReadFromJsonAsync<string>()).Should().Be("Preparatul nu există.");
        (await IntegrationTestData.ReadReviewsAsync(factory)).Should().BeEmpty();
    }

    [Fact]
    public async Task Given_NoToken_When_Reviewing_Then_ReturnsUnauthorizedWithoutStoring()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        var (_, menuItemId) = await IntegrationTestData.SeedOrderedDishAsync(factory, OrderStatus.PickedUp);

        using var response = await client.PostAsJsonAsync(Route(menuItemId), new CreateReviewRequest(5));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        await IntegrationTestData.AssertProblemDetailsOrEmptyAsync(response);
        (await IntegrationTestData.ReadReviewsAsync(factory)).Should().BeEmpty();
    }

    [Theory]
    [InlineData(UserRole.KitchenStaff)]
    [InlineData(UserRole.CanteenAdmin)]
    public async Task Given_StaffRole_When_Reviewing_Then_ReturnsForbiddenWithoutStoring(UserRole role)
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        var (_, menuItemId) = await IntegrationTestData.SeedOrderedDishAsync(factory, OrderStatus.PickedUp);
        IntegrationTestData.AuthenticateAs(factory, client, role);

        using var response = await client.PostAsJsonAsync(Route(menuItemId), new CreateReviewRequest(5));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        await IntegrationTestData.AssertProblemDetailsOrEmptyAsync(response);
        (await IntegrationTestData.ReadReviewsAsync(factory)).Should().BeEmpty();
    }

    private static string Route(Guid menuItemId) => $"/api/v1/menu-items/{menuItemId}/reviews";
}
