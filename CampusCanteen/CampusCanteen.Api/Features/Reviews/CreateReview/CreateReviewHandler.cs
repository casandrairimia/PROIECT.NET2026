using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Domain.MenuItems;
using CampusCanteen.Api.Domain.Reviews;

namespace CampusCanteen.Api.Features.Reviews.CreateReview;

public sealed class CreateReviewHandler(
    IMenuItemRepository menuItemRepository,
    IMenuItemReviewRepository reviewRepository,
    TimeProvider timeProvider)
    : ICommandHandler<CreateReviewCommand, Result<CreateReviewResponse>>
{
    public async Task<Result<CreateReviewResponse>> HandleAsync(
        CreateReviewCommand command, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var created = MenuItemReview.Create(command.StudentId, command.MenuItemId,
            command.Rating, command.Comment, timeProvider.GetUtcNow());
        if (created.IsFailure)
            return Result<CreateReviewResponse>.Failure(created.Error);

        if (await menuItemRepository.GetByIdAsync(command.MenuItemId, cancellationToken) is null)
            return Result<CreateReviewResponse>.Failure(
                Error.NotFound("Review.MenuItemNotFound", "Preparatul nu există."));

        if (await reviewRepository.ExistsAsync(command.StudentId, command.MenuItemId, cancellationToken))
            return Result<CreateReviewResponse>.Failure(MenuItemReview.AlreadyReviewed);

        if (!await reviewRepository.HasPickedUpMenuItemAsync(command.StudentId, command.MenuItemId, cancellationToken))
            return Result<CreateReviewResponse>.Failure(Error.Conflict(
                "Review.NotEligible", "Poți evalua doar preparatele din comenzile pe care le-ai ridicat."));

        var review = created.Value;
        var added = await reviewRepository.AddAsync(review, cancellationToken);
        if (added.IsFailure)
            return Result<CreateReviewResponse>.Failure(added.Error);

        return Result<CreateReviewResponse>.Success(new CreateReviewResponse(
            review.Id, review.MenuItemId, review.Rating, review.Comment, review.CreatedAt));
    }
}
