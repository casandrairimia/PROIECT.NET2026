using CampusCanteen.Api.Domain.Auth;
using CampusCanteen.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CampusCanteen.Api.Infrastructure.Repositories;

public sealed class EfOtpChallengeRepository(CampusCanteenDbContext db) : IOtpChallengeRepository
{
    public void Add(OtpChallenge challenge) => db.OtpChallenges.Add(challenge);

    public Task<OtpChallenge?> GetForUpdateAsync(Guid id, CancellationToken cancellationToken) =>
        db.OtpChallenges.SingleOrDefaultAsync(challenge => challenge.Id == id, cancellationToken);
}
