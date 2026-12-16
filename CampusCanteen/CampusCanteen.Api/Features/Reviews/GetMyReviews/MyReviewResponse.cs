namespace CampusCanteen.Api.Features.Reviews.GetMyReviews;

public sealed record MyReviewResponse(
    Guid Id,
    Guid MenuItemId,
    int Rating,
    string? Comment,
    DateTimeOffset CreatedAt);
