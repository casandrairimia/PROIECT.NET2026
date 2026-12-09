using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Common.Http;
using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Features.DailyMenus.GetDailyMenuById;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.DailyMenus.DuplicateDailyMenu;

public static class DuplicateDailyMenuEndpoint
{
    public static void Map(RouteGroupBuilder group, string routeNamePrefix)
    {
        group.MapPost("/{id:guid}/duplicate", Handle)
            .WithName($"{routeNamePrefix}DuplicateDailyMenu")
            .WithSummary("Copies a daily menu to another date, including its dishes and configured stocks");
    }

    private static async Task<Results<
        Created<GetDailyMenuByIdResponse>,
        BadRequest<string>,
        NotFound<string>,
        Conflict<string>>> Handle(
        Guid id,
        DuplicateDailyMenuRequest request,
        ICommandHandler<
            DuplicateDailyMenuCommand,
            Result<GetDailyMenuByIdResponse>> handler,
        HttpRequest httpRequest,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(
            new DuplicateDailyMenuCommand(id, request.Date),
            cancellationToken);

        var path = httpRequest.Path.Value ?? string.Empty;
        const string suffix = "/duplicate";
        var sourcePath = path.EndsWith(suffix, StringComparison.OrdinalIgnoreCase)
            ? path[..^suffix.Length]
            : path;
        var collectionPath = sourcePath[..sourcePath.LastIndexOf('/')];
        var newId = result.IsSuccess ? result.Value.Id : Guid.Empty;

        return ResultHttpMapper.ToCreateWithNotFoundResult(
            result,
            $"{collectionPath}/{newId}");
    }
}
