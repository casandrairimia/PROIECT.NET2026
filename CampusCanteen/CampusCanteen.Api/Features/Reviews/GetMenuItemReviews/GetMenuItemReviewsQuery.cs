namespace CampusCanteen.Api.Features.Reviews.GetMenuItemReviews;

public sealed record GetMenuItemReviewsQuery(Guid MenuItemId, int Page, int PageSize);
