using CampusCanteen.Api.Features.Reviews.CreateReview;
using CampusCanteen.Api.Features.Reviews.GetMenuItemReviews;
using CampusCanteen.Api.Features.Reviews.GetMyReviews;

namespace CampusCanteen.Api.Features.Reviews;

public static class ReviewEndpoints
{
    public static void MapReviewEndpoints(this WebApplication app)
    {
        var menuItemGroup = app.MapGroup("/api/v1/menu-items");
        CreateReviewEndpoint.Map(menuItemGroup);
        GetMenuItemReviewsEndpoint.Map(menuItemGroup);

        GetMyReviewsEndpoint.Map(app.MapGroup("/api/v1/reviews"));
    }
}
