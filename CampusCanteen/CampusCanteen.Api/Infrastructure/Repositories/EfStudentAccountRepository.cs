using CampusCanteen.Api.Domain.Auth;
using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace CampusCanteen.Api.Infrastructure.Repositories;

public sealed class EfStudentAccountRepository(CampusCanteenDbContext db) : IStudentAccountRepository
{
    private const int SqliteUniqueConstraint = 2067;

    public async Task<Result<bool>> AddAsync(StudentAccount account, CancellationToken cancellationToken)
    {
        db.StudentAccounts.Add(account);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return Result<bool>.Success(true);
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is SqliteException { SqliteExtendedErrorCode: SqliteUniqueConstraint })
        {
            db.Entry(account).State = EntityState.Detached;
            return Result<bool>.Failure(
                Error.Conflict("Auth.EmailAlreadyExists", "Există deja un cont cu acest email."));
        }
    }

    public Task<string?> FindEmailByIdAsync(Guid studentId, CancellationToken cancellationToken) =>
        db.StudentAccounts.AsNoTracking()
            .Where(account => account.Id == studentId)
            .Select(account => account.Email)
            .SingleOrDefaultAsync(cancellationToken);

    public Task<StudentAccount?> FindByEmailAsync(string email, CancellationToken cancellationToken)
    {
        var normalizedEmail = email.Trim().ToUpperInvariant();
        return db.StudentAccounts.AsNoTracking()
            .SingleOrDefaultAsync(account => account.NormalizedEmail == normalizedEmail, cancellationToken);
    }

    public Task<StudentAccount?> FindByIdForUpdateAsync(Guid id, CancellationToken cancellationToken) =>
        db.StudentAccounts.SingleOrDefaultAsync(account => account.Id == id, cancellationToken);
}
