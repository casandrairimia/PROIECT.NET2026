namespace CampusCanteen.Api.Features.Reviews.CreateReview;

public sealed record CreateReviewResponse(
    Guid Id,
    Guid MenuItemId,
    int Rating,
    string? Comment,
    DateTimeOffset CreatedAt);
