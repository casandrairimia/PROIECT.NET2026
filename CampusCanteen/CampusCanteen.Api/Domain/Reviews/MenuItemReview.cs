using CampusCanteen.Api.Domain.Common;

namespace CampusCanteen.Api.Domain.Reviews;

public sealed class MenuItemReview
{
    public const int MinRating = 1;
    public const int MaxRating = 5;
    public const int MaxCommentLength = 500;

    // Shared by the handler's check and the repository's unique-index conflict.
    public static readonly Error AlreadyReviewed =
        Error.Conflict("Review.AlreadyExists", "Ai evaluat deja acest preparat.");

    public Guid Id { get; private set; }
    public Guid StudentId { get; private set; }
    public Guid MenuItemId { get; private set; }
    public int Rating { get; private set; }
    public string? Comment { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    private MenuItemReview() { }

    public static Result<MenuItemReview> Create(
        Guid studentId,
        Guid menuItemId,
        int rating,
        string? comment,
        DateTimeOffset createdAt)
    {
        if (studentId == Guid.Empty)
            return Result<MenuItemReview>.Failure(
                Error.Validation("Review.EmptyStudentId", "Studentul este obligatoriu."));

        if (menuItemId == Guid.Empty)
            return Result<MenuItemReview>.Failure(
                Error.Validation("Review.EmptyMenuItemId", "Preparatul este obligatoriu."));

        if (rating is < MinRating or > MaxRating)
            return Result<MenuItemReview>.Failure(
                Error.Validation("Review.InvalidRating", $"Nota trebuie să fie între {MinRating} și {MaxRating}."));

        var normalizedComment = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim();
        if (normalizedComment?.Length > MaxCommentLength)
            return Result<MenuItemReview>.Failure(
                Error.Validation("Review.CommentTooLong", $"Comentariul poate avea cel mult {MaxCommentLength} de caractere."));

        return Result<MenuItemReview>.Success(new MenuItemReview
        {
            Id = Guid.NewGuid(),
            StudentId = studentId,
            MenuItemId = menuItemId,
            Rating = rating,
            Comment = normalizedComment,
            CreatedAt = createdAt
        });
    }
}
