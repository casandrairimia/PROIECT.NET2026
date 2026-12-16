using CampusCanteen.Api.Domain;
using CampusCanteen.Api.Domain.MenuItems;
using CampusCanteen.Api.Domain.Reviews;
using CampusCanteen.Api.Features.Reviews.GetMenuItemReviews;
using CampusCanteen.Api.Tests.Fakes;
using FluentAssertions;

namespace CampusCanteen.Api.Tests.Features.Reviews.GetMenuItemReviews;

public class GetMenuItemReviewsHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 3, 12, 0, 0, TimeSpan.Zero);
    private readonly MenuItem _item = MenuItem.Create("Soup", "Vegetable soup", 12.50m, ["Carrot"], []).Value;

    [Fact]
    public async Task Given_Reviews_When_GettingPage_Then_ReturnsPageWithAverageAndTotalOfAllReviews()
    {
        var older = MenuItemReview.Create(Guid.NewGuid(), _item.Id, 2, "Rece", Now).Value;
        var newer = MenuItemReview.Create(Guid.NewGuid(), _item.Id, 5, null, Now.AddMinutes(1)).Value;
        var reviews = new FakeMenuItemReviewRepository(older, newer);
        var handler = new GetMenuItemReviewsHandler(new FakeMenuItemRepository(_item), reviews);

        var result = await handler.HandleAsync(new GetMenuItemReviewsQuery(_item.Id, 2, 1));

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeEquivalentTo(new GetMenuItemReviewsResponse(
            [new MenuItemReviewResponse(older.Id, 2, "Rece", Now)], 3.5, 2, 2, 1));
        reviews.Reviews.Should().Equal(older, newer);
    }

    [Fact]
    public async Task Given_NoReviews_When_GettingPage_Then_ReturnsEmptyPageWithoutAverage()
    {
        var handler = new GetMenuItemReviewsHandler(
            new FakeMenuItemRepository(_item), new FakeMenuItemReviewRepository());

        var result = await handler.HandleAsync(new GetMenuItemReviewsQuery(_item.Id, 1, 100));

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeEquivalentTo(new GetMenuItemReviewsResponse([], null, 0, 1, 100));
    }

    [Theory]
    [InlineData(0, 10)]
    [InlineData(1, 0)]
    [InlineData(1, 101)]
    [InlineData(int.MaxValue, 100)]
    public async Task Given_InvalidPagination_When_GettingPage_Then_ReturnsValidationError(int page, int pageSize)
    {
        var handler = new GetMenuItemReviewsHandler(
            new FakeMenuItemRepository(_item), new FakeMenuItemReviewRepository());

        var result = await handler.HandleAsync(new GetMenuItemReviewsQuery(_item.Id, page, pageSize));

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Review.InvalidPagination");
        result.Error.Type.Should().Be(ErrorType.Validation);
    }

    [Fact]
    public async Task Given_UnknownDish_When_GettingPage_Then_ReturnsNotFound()
    {
        var handler = new GetMenuItemReviewsHandler(
            new FakeMenuItemRepository(_item), new FakeMenuItemReviewRepository());

        var result = await handler.HandleAsync(new GetMenuItemReviewsQuery(Guid.NewGuid(), 1, 10));

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Review.MenuItemNotFound");
        result.Error.Type.Should().Be(ErrorType.NotFound);
    }
}
