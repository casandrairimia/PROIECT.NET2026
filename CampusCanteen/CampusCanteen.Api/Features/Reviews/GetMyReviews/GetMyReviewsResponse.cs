namespace CampusCanteen.Api.Features.Reviews.GetMyReviews;

public sealed record GetMyReviewsResponse(IReadOnlyList<MyReviewResponse> Items);
