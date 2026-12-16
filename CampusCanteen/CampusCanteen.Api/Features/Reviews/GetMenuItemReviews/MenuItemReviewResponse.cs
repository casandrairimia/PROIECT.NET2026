namespace CampusCanteen.Api.Features.Reviews.GetMenuItemReviews;

// The list is public, so it must not expose who wrote the review.
public sealed record MenuItemReviewResponse(Guid Id, int Rating, string? Comment, DateTimeOffset CreatedAt);
