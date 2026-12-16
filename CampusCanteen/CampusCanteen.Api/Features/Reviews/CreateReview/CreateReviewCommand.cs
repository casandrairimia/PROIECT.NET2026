namespace CampusCanteen.Api.Features.Reviews.CreateReview;

public sealed record CreateReviewCommand(Guid StudentId, Guid MenuItemId, int Rating, string? Comment);
