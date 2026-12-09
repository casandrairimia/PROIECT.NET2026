using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Domain;
using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Features.StudentProfiles;
using Microsoft.AspNetCore.Mvc;

namespace CampusCanteen.Api.Features.Waitlist.JoinWaitlist;

public static class JoinWaitlistEndpoint
{
    public static void MapJoinWaitlist(this WebApplication app)
    {
        app.MapPost("/api/v1/waitlist", Handle)
            .RequireAuthorization(AuthPolicies.Student)
            .WithName("V1JoinWaitlist")
            .WithSummary("Enroll in waitlist for an out-of-stock dish");
    }

    private static async Task<IResult> Handle(
        [FromBody] JoinWaitlistCommand command,
        [FromServices] JoinWaitlistHandler handler,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        if (!StudentProfileEndpoints.TryGetStudentId(context.User, out var studentId))
            return Results.Unauthorized();

        var result = await handler.HandleAsync(studentId, command, cancellationToken);
        
        if (result.IsSuccess)
            return Results.NoContent();

        return result.Error.Type switch
        {
            ErrorType.NotFound => Results.NotFound(result.Error.Message),
            ErrorType.Conflict => Results.Conflict(result.Error.Message),
            _ => Results.BadRequest(result.Error.Message)
        };
    }
}
