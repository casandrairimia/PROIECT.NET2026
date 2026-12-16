using CampusCanteen.Api.Domain;
using CampusCanteen.Api.Domain.MenuItems;
using CampusCanteen.Api.Domain.Reviews;
using CampusCanteen.Api.Features.Reviews.CreateReview;
using CampusCanteen.Api.Tests.Fakes;
using FluentAssertions;

namespace CampusCanteen.Api.Tests.Features.Reviews.CreateReview;

public class CreateReviewHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 3, 12, 0, 0, TimeSpan.Zero);
    private readonly Guid _studentId = Guid.NewGuid();
    private readonly MenuItem _item = MenuItem.Create("Soup", "Vegetable soup", 12.50m, ["Carrot"], []).Value;

    [Fact]
    public async Task Given_PickedUpDish_When_Handling_Then_StoresReviewAndReturnsIt()
    {
        var reviews = new FakeMenuItemReviewRepository { PickedUp = { (_studentId, _item.Id) } };
        var handler = CreateHandler(reviews);

        var result = await handler.HandleAsync(new CreateReviewCommand(_studentId, _item.Id, 4, " Bun "));

        result.IsSuccess.Should().BeTrue();
        var stored = reviews.Reviews.Should().ContainSingle().Subject;
        stored.StudentId.Should().Be(_studentId);
        result.Value.Should().Be(new CreateReviewResponse(stored.Id, _item.Id, 4, "Bun", Now));
    }

    [Fact]
    public async Task Given_InvalidRating_When_Handling_Then_ReturnsValidationErrorWithoutStoring()
    {
        var reviews = new FakeMenuItemReviewRepository { PickedUp = { (_studentId, _item.Id) } };
        var handler = CreateHandler(reviews);

        var result = await handler.HandleAsync(new CreateReviewCommand(_studentId, _item.Id, 6, null));

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Review.InvalidRating");
        result.Error.Type.Should().Be(ErrorType.Validation);
        reviews.Reviews.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_UnknownDish_When_Handling_Then_ReturnsNotFoundWithoutStoring()
    {
        var reviews = new FakeMenuItemReviewRepository();
        var handler = CreateHandler(reviews);

        var result = await handler.HandleAsync(new CreateReviewCommand(_studentId, Guid.NewGuid(), 4, null));

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Review.MenuItemNotFound");
        result.Error.Type.Should().Be(ErrorType.NotFound);
        reviews.Reviews.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_DishPickedUpOnlyByAnotherStudent_When_Handling_Then_ReturnsConflictWithoutStoring()
    {
        var reviews = new FakeMenuItemReviewRepository { PickedUp = { (Guid.NewGuid(), _item.Id) } };
        var handler = CreateHandler(reviews);

        var result = await handler.HandleAsync(new CreateReviewCommand(_studentId, _item.Id, 4, null));

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Review.NotEligible");
        result.Error.Type.Should().Be(ErrorType.Conflict);
        reviews.Reviews.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_ExistingReview_When_Handling_Then_ReturnsConflictAndKeepsOriginal()
    {
        var existing = MenuItemReview.Create(_studentId, _item.Id, 2, null, Now).Value;
        var reviews = new FakeMenuItemReviewRepository(existing) { PickedUp = { (_studentId, _item.Id) } };
        var handler = CreateHandler(reviews);

        var result = await handler.HandleAsync(new CreateReviewCommand(_studentId, _item.Id, 5, null));

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(MenuItemReview.AlreadyReviewed);
        reviews.Reviews.Should().ContainSingle().Which.Should().BeSameAs(existing);
    }

    [Fact]
    public async Task Given_ReviewSavedConcurrently_When_Handling_Then_PropagatesRepositoryConflict()
    {
        var reviews = new FakeMenuItemReviewRepository
        {
            PickedUp = { (_studentId, _item.Id) },
            AddFailure = MenuItemReview.AlreadyReviewed
        };
        var handler = CreateHandler(reviews);

        var result = await handler.HandleAsync(new CreateReviewCommand(_studentId, _item.Id, 4, null));

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(MenuItemReview.AlreadyReviewed);
        reviews.Reviews.Should().BeEmpty();
    }

    private CreateReviewHandler CreateHandler(FakeMenuItemReviewRepository reviews) =>
        new(new FakeMenuItemRepository(_item), reviews, new ManualTimeProvider(Now));
}
