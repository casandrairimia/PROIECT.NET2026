using System.Security.Claims;
using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Domain.Waitlist;

namespace CampusCanteen.Api.Features.Waitlist;

public sealed record MyWaitlistResponse(IReadOnlyCollection<Guid> DailyMenuEntryIds);

public static class GetMyWaitlistEndpoint
{
    public static void MapGetMyWaitlist(this WebApplication app)
    {
        app.MapGet("/api/v1/waitlist/mine", HandleAsync)
            .RequireStudent()
            .WithName("V1GetMyWaitlist")
            .WithSummary("Get the signed-in student's stock alerts");
    }

    private static async Task<IResult> HandleAsync(
        ClaimsPrincipal user,
        IStockWaitlistRepository waitlistRepository,
        CancellationToken cancellationToken)
    {
        var studentId = StudentIdentity.GetStudentId(user);
        var entries = await waitlistRepository.GetAllForStudentAsync(studentId, cancellationToken);
        var response = new MyWaitlistResponse(entries.Select(entry => entry.DailyMenuEntryId).ToArray());
        return Results.Ok(response);
    }
}
