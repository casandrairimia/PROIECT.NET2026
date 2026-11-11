using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Domain.StudentProfiles;
using CampusCanteen.Api.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace CampusCanteen.Api.Infrastructure.Repositories;

public sealed class EfStudentProfileRepository(CampusCanteenDbContext db) : IStudentProfileRepository
{
    private const int SqlitePrimaryKeyConstraint = 1555;

    public Task<StudentProfile?> GetAsync(Guid studentId, CancellationToken cancellationToken = default) =>
        db.StudentProfiles.AsNoTracking()
            .SingleOrDefaultAsync(profile => profile.StudentId == studentId, cancellationToken);

    public Task<StudentProfile?> GetForUpdateAsync(Guid studentId, CancellationToken cancellationToken = default) =>
        db.StudentProfiles.SingleOrDefaultAsync(profile => profile.StudentId == studentId, cancellationToken);

    public async Task<Result<bool>> AddAsync(StudentProfile profile, CancellationToken cancellationToken = default)
    {
        db.StudentProfiles.Add(profile);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return Result<bool>.Success(true);
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is SqliteException { SqliteExtendedErrorCode: SqlitePrimaryKeyConstraint }
            && exception.Entries.Any(entry => ReferenceEquals(entry.Entity, profile)))
        {
            db.Entry(profile).State = EntityState.Detached;
            return Result<bool>.Failure(Error.Conflict(
                "StudentProfile.AlreadyExists", "A profile already exists for this student."));
        }
    }

    public async Task<Result<bool>> UpdateAsync(StudentProfile profile, CancellationToken cancellationToken = default)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return Result<bool>.Success(true);
        }
        catch (DbUpdateConcurrencyException exception) when (
            exception.Entries.Any(entry => ReferenceEquals(entry.Entity, profile)))
        {
            db.Entry(profile).State = EntityState.Detached;
            return Result<bool>.Failure(Error.Conflict(
                "StudentProfile.ConcurrencyConflict", "The profile changed. Reload it and try again."));
        }
    }
}
