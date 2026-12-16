using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Domain.MenuItems;
using CampusCanteen.Api.Domain.Reviews;

namespace CampusCanteen.Api.Features.Reviews.GetMenuItemReviews;

public sealed class GetMenuItemReviewsHandler(
    IMenuItemRepository menuItemRepository,
    IMenuItemReviewRepository reviewRepository)
    : IQueryHandler<GetMenuItemReviewsQuery, Result<GetMenuItemReviewsResponse>>
{
    private const int MaxPageSize = 100;

    public async Task<Result<GetMenuItemReviewsResponse>> HandleAsync(
        GetMenuItemReviewsQuery query, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (query.Page < 1 || query.PageSize is < 1 or > MaxPageSize
            || (long)(query.Page - 1) * query.PageSize > int.MaxValue)
            return Result<GetMenuItemReviewsResponse>.Failure(Error.Validation(
                "Review.InvalidPagination",
                $"Pagina trebuie să fie pozitivă, iar dimensiunea ei între 1 și {MaxPageSize}."));

        if (await menuItemRepository.GetByIdAsync(query.MenuItemId, cancellationToken) is null)
            return Result<GetMenuItemReviewsResponse>.Failure(
                Error.NotFound("Review.MenuItemNotFound", "Preparatul nu există."));

        var page = await reviewRepository.GetPageAsync(
            query.MenuItemId, query.Page, query.PageSize, cancellationToken);
        var items = page.Items
            .Select(review => new MenuItemReviewResponse(review.Id, review.Rating, review.Comment, review.CreatedAt))
            .ToArray();

        return Result<GetMenuItemReviewsResponse>.Success(new GetMenuItemReviewsResponse(
            Array.AsReadOnly(items), page.AverageRating, page.TotalCount, query.Page, query.PageSize));
    }
}
