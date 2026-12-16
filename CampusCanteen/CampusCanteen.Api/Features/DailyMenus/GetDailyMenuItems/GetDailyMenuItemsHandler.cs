using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Domain.MenuItems;

namespace CampusCanteen.Api.Features.DailyMenus.GetDailyMenuItems;

public sealed class GetDailyMenuItemsHandler(IMenuCatalogRepository repository)
    : IQueryHandler<GetDailyMenuItemsQuery, Result<GetDailyMenuItemsResponse>>
{
    public async Task<Result<GetDailyMenuItemsResponse>> HandleAsync(
        GetDailyMenuItemsQuery query,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (query.DailyMenuId == Guid.Empty)
            return Invalid("Daily menu ID cannot be empty.");
        if (query.Page < 1)
            return Invalid("Page must be greater than zero.");
        if (query.PageSize is < 1 or > 100)
            return Invalid("Page size must be between 1 and 100.");
        if (query.Search?.Length > 100)
            return Invalid("Search text cannot exceed 100 characters.");
        if (query.ExcludedAllergens?.Any(value => string.IsNullOrWhiteSpace(value) || value.Length > 100) == true)
            return Invalid("Each allergen filter must contain 1 to 100 characters.");

        var allergens = query.ExcludedAllergens?
            .Select(value => value.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray() ?? [];
        var page = await repository.GetDailyMenuItemsAsync(
            query.DailyMenuId,
            query.IncludeDrafts,
            string.IsNullOrWhiteSpace(query.Search) ? null : query.Search.Trim(),
            query.AvailableOnly,
            allergens,
            query.Page,
            query.PageSize,
            cancellationToken);

        if (page is null)
            return Result<GetDailyMenuItemsResponse>.Failure(
                Error.NotFound("DailyMenu.NotFound", "Daily menu not found."));

        return Result<GetDailyMenuItemsResponse>.Success(new GetDailyMenuItemsResponse(
            page.Items,
            page.TotalCount,
            query.Page,
            query.PageSize,
            (int)Math.Ceiling(page.TotalCount / (double)query.PageSize)));
    }

    private static Result<GetDailyMenuItemsResponse> Invalid(string message) =>
        Result<GetDailyMenuItemsResponse>.Failure(Error.Validation("DailyMenuItems.InvalidQuery", message));
}
