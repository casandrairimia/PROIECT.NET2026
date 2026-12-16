using CampusCanteen.Api.Domain.Reviews;
using CampusCanteen.Api.Features.Reviews.GetMyReviews;
using CampusCanteen.Api.Tests.Fakes;
using FluentAssertions;

namespace CampusCanteen.Api.Tests.Features.Reviews.GetMyReviews;

public class GetMyReviewsHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 3, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Given_ReviewsOfSeveralStudents_When_GettingMine_Then_ReturnsOnlyOwnReviews()
    {
        var studentId = Guid.NewGuid();
        var own = MenuItemReview.Create(studentId, Guid.NewGuid(), 4, "Bun", Now).Value;
        var other = MenuItemReview.Create(Guid.NewGuid(), own.MenuItemId, 1, null, Now).Value;
        var reviews = new FakeMenuItemReviewRepository(own, other);
        var handler = new GetMyReviewsHandler(reviews);

        var result = await handler.HandleAsync(new GetMyReviewsQuery(studentId));

        result.IsSuccess.Should().BeTrue();
        result.Value.Items.Should().Equal(new MyReviewResponse(own.Id, own.MenuItemId, 4, "Bun", Now));
        reviews.Reviews.Should().Equal(own, other);
    }

    [Fact]
    public async Task Given_NoReviews_When_GettingMine_Then_ReturnsEmptyList()
    {
        var handler = new GetMyReviewsHandler(new FakeMenuItemReviewRepository());

        var result = await handler.HandleAsync(new GetMyReviewsQuery(Guid.NewGuid()));

        result.IsSuccess.Should().BeTrue();
        result.Value.Items.Should().BeEmpty();
    }
}
