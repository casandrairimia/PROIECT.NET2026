using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Common.Http;
using CampusCanteen.Api.Common.Results;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.MenuItems.GetMenuItemById;

public static class GetMenuItemByIdEndpoint
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapGet("/{id:guid}", Handle);
    }

    private static Results<Ok<GetMenuItemByIdResponse>, NotFound> Handle(
        [AsParameters] GetMenuItemByIdRequest request,
        IQueryHandler<GetMenuItemByIdQuery, Result<GetMenuItemByIdResponse>> handler,
        CancellationToken cancellationToken)
    {
        var query = new GetMenuItemByIdQuery(request.Id);
        var result = handler.Handle(query, cancellationToken);
        return ResultHttpMapper.ToGetMenuItemByIdResult(result);
    }
}
