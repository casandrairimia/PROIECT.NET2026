namespace CampusCanteen.Api.Features.Reviews.GetMenuItemReviews;

public sealed record GetMenuItemReviewsResponse(
    IReadOnlyList<MenuItemReviewResponse> Items,
    double? AverageRating,
    int TotalCount,
    int Page,
    int PageSize);
