using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Features.StudentProfiles;
using CampusCanteen.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CampusCanteen.Api.Features.Waitlist.GetMyWaitlist;

public static class GetMyWaitlistEndpoint
{
    public static void MapGetMyWaitlist(this WebApplication app)
    {
        app.MapGet("/api/v1/waitlist", Handle)
            .RequireAuthorization(AuthPolicies.Student)
            .WithName("V1GetMyWaitlist")
            .WithSummary("Get daily menu entry IDs the student is waitlisted for");
    }

    private static async Task<IResult> Handle(
        CampusCanteenDbContext db,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        if (!StudentProfileEndpoints.TryGetStudentId(context.User, out var studentId))
            return Results.Unauthorized();

        var entryIds = await db.StockWaitlist
            .Where(e => e.StudentId == studentId)
            .Select(e => e.DailyMenuEntryId)
            .ToListAsync(cancellationToken);

        return Results.Ok(entryIds);
    }
}
