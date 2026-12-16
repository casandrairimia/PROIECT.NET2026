using System.Security.Claims;
using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Domain.Favorites;
using CampusCanteen.Api.Features.StudentProfiles;

namespace CampusCanteen.Api.Features.Favorites;

public static class FavoriteEndpoints
{
    public static void MapFavoriteEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/v1/student/favorites")
            .WithTags("Favorites").RequireAuthorization(AuthPolicies.Student);
        group.MapGet("/", List);
        group.MapPut("/{itemId:guid}", Save);
        group.MapDelete("/{itemId:guid}", Remove);
    }

    private static async Task<IResult> List(ClaimsPrincipal user, IFavoriteRepository favorites, CancellationToken token)
    {
        if (!StudentProfileEndpoints.TryGetStudentId(user, out var studentId))
            return TypedResults.Unauthorized();

        return TypedResults.Ok(await favorites.ListAsync(studentId, token));
    }

    private static async Task<IResult> Save(Guid itemId, ClaimsPrincipal user, IFavoriteRepository favorites, CancellationToken token)
    {
        if (!StudentProfileEndpoints.TryGetStudentId(user, out var studentId))
            return TypedResults.Unauthorized();

        return await favorites.SaveAsync(studentId, itemId, token)
            ? TypedResults.NoContent()
            : TypedResults.NotFound();
    }

    private static async Task<IResult> Remove(Guid itemId, ClaimsPrincipal user, IFavoriteRepository favorites, CancellationToken token)
    {
        if (!StudentProfileEndpoints.TryGetStudentId(user, out var studentId))
            return TypedResults.Unauthorized();

        await favorites.RemoveAsync(studentId, itemId, token);
        return TypedResults.NoContent();
    }
}
