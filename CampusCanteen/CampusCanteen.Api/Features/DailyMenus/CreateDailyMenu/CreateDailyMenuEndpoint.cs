using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Common.Http;
using CampusCanteen.Api.Domain.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.DailyMenus.CreateDailyMenu;

public static class CreateDailyMenuEndpoint
{
    public static void Map(RouteGroupBuilder group, string routeNamePrefix)
    {
        group.MapPost("/", Handle)
            .WithName($"{routeNamePrefix}CreateDailyMenu")
            .WithSummary("Creates a daily menu");
    }

    private static async Task<Results<Created<CreateDailyMenuResponse>, BadRequest<string>, Conflict<string>>> Handle(
        CreateDailyMenuRequest request,
        ICommandHandler<CreateDailyMenuCommand, Result<CreateDailyMenuResponse>> handler,
        HttpRequest httpRequest,
        CancellationToken cancellationToken)
    {
        var command = new CreateDailyMenuCommand(request.Date, request.OrderCutoff);
        var result = await handler.HandleAsync(command, cancellationToken);
        var path = httpRequest.Path.ToUriComponent().TrimEnd('/');
        var location = $"{path}/{(result.IsSuccess ? result.Value.Id : Guid.Empty)}";

        return ResultHttpMapper.ToCreateDailyMenuResult(result, location);
    }
}
