using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Common.Http;
using CampusCanteen.Api.Common.Results;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.DailyMenus.CreateDailyMenu;

public static class CreateDailyMenuEndpoint
{
    public static void Map(RouteGroupBuilder group)
    {
        group.MapPost("/", Handle).WithName("CreateDailyMenu").WithSummary("Creates a daily menu");
    }

    private static Results<Created<CreateDailyMenuResponse>, BadRequest<string>, Conflict<string>> Handle(
        CreateDailyMenuRequest request,
        ICommandHandler<CreateDailyMenuCommand, Result<CreateDailyMenuResponse>> handler,
        CancellationToken cancellationToken)
    {
        var command = new CreateDailyMenuCommand(request.Date, request.OrderCutoff);
        var result = handler.Handle(command, cancellationToken);
        return ResultHttpMapper.ToCreateDailyMenuResult(result);
    }
}
