using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Domain;
using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Features.StudentProfiles;
using Microsoft.AspNetCore.Mvc;

namespace CampusCanteen.Api.Features.Waitlist.LeaveWaitlist;

public static class LeaveWaitlistEndpoint
{
    public static void MapLeaveWaitlist(this WebApplication app)
    {
        app.MapDelete("/api/v1/waitlist", Handle)
            .RequireAuthorization(AuthPolicies.Student)
            .WithName("V1LeaveWaitlist")
            .WithSummary("Leave waitlist for a dish");
    }

    private static async Task<IResult> Handle(
        [FromBody] LeaveWaitlistCommand command,
        [FromServices] LeaveWaitlistHandler handler,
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
            _ => Results.BadRequest(result.Error.Message)
        };
    }
}
