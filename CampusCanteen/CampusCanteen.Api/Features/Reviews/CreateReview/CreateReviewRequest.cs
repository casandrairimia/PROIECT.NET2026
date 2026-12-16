namespace CampusCanteen.Api.Features.Reviews.CreateReview;

public sealed record CreateReviewRequest(int Rating, string? Comment = null);
