using CampusCanteen.Api.Domain;
using CampusCanteen.Api.Domain.Reviews;
using FluentAssertions;

namespace CampusCanteen.Api.Tests.Domain.Reviews;

public class MenuItemReviewTests
{
    private static readonly Guid StudentId = Guid.Parse("0d8e6b3a-2f41-4c7e-9a15-6b3c2d1e0f9a");
    private static readonly Guid MenuItemId = Guid.Parse("7a2c4e6f-8b1d-4f3a-b5c7-9d0e1f2a3b4c");
    private static readonly DateTimeOffset CreatedAt = new(2026, 11, 3, 12, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(5)]
    public void Given_RatingInRange_When_Creating_Then_StoresAllValues(int rating)
    {
        var result = MenuItemReview.Create(StudentId, MenuItemId, rating, "Foarte bun", CreatedAt);

        result.IsSuccess.Should().BeTrue();
        result.Value.Id.Should().NotBeEmpty();
        result.Value.Should().BeEquivalentTo(new
        {
            StudentId, MenuItemId, Rating = rating, Comment = "Foarte bun", CreatedAt
        });
    }

    [Theory]
    [InlineData(int.MinValue)]
    [InlineData(0)]
    [InlineData(6)]
    [InlineData(int.MaxValue)]
    public void Given_RatingOutOfRange_When_Creating_Then_ReturnsValidationError(int rating)
    {
        var result = MenuItemReview.Create(StudentId, MenuItemId, rating, null, CreatedAt);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Review.InvalidRating");
        result.Error.Type.Should().Be(ErrorType.Validation);
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("", null)]
    [InlineData("   ", null)]
    [InlineData("  Bun  ", "Bun")]
    public void Given_BlankOrPaddedComment_When_Creating_Then_NormalizesComment(string? comment, string? expected)
    {
        var result = MenuItemReview.Create(StudentId, MenuItemId, 4, comment, CreatedAt);

        result.IsSuccess.Should().BeTrue();
        result.Value.Comment.Should().Be(expected);
    }

    [Fact]
    public void Given_PaddedCommentWithMaximumLength_When_Creating_Then_Succeeds()
    {
        var comment = $" {new string('a', 500)} ";

        var result = MenuItemReview.Create(StudentId, MenuItemId, 4, comment, CreatedAt);

        result.IsSuccess.Should().BeTrue();
        result.Value.Comment.Should().HaveLength(500);
    }

    [Fact]
    public void Given_CommentLongerThanMaximum_When_Creating_Then_ReturnsValidationError()
    {
        var comment = new string('a', 501);

        var result = MenuItemReview.Create(StudentId, MenuItemId, 4, comment, CreatedAt);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Review.CommentTooLong");
        result.Error.Type.Should().Be(ErrorType.Validation);
    }

    [Fact]
    public void Given_EmptyStudentId_When_Creating_Then_ReturnsValidationError()
    {
        var result = MenuItemReview.Create(Guid.Empty, MenuItemId, 4, null, CreatedAt);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Review.EmptyStudentId");
        result.Error.Type.Should().Be(ErrorType.Validation);
    }

    [Fact]
    public void Given_EmptyMenuItemId_When_Creating_Then_ReturnsValidationError()
    {
        var result = MenuItemReview.Create(StudentId, Guid.Empty, 4, null, CreatedAt);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Review.EmptyMenuItemId");
        result.Error.Type.Should().Be(ErrorType.Validation);
    }
}
