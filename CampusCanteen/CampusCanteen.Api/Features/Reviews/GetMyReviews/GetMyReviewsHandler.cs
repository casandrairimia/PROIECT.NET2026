using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Domain.Reviews;

namespace CampusCanteen.Api.Features.Reviews.GetMyReviews;

public sealed class GetMyReviewsHandler(IMenuItemReviewRepository repository)
    : IQueryHandler<GetMyReviewsQuery, Result<GetMyReviewsResponse>>
{
    public async Task<Result<GetMyReviewsResponse>> HandleAsync(
        GetMyReviewsQuery query, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var reviews = await repository.GetByStudentAsync(query.StudentId, cancellationToken);
        var items = reviews
            .Select(review => new MyReviewResponse(
                review.Id, review.MenuItemId, review.Rating, review.Comment, review.CreatedAt))
            .ToArray();

        return Result<GetMyReviewsResponse>.Success(new GetMyReviewsResponse(Array.AsReadOnly(items)));
    }
}
