namespace CampusCanteen.Api.Domain.Reviews;

// TotalCount and AverageRating cover all reviews of the dish, not only this page.
public sealed record MenuItemReviewPage(
    IReadOnlyList<MenuItemReview> Items,
    int TotalCount,
    double? AverageRating);
