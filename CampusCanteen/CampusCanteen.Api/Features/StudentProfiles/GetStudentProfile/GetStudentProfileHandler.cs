using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Domain.Auth;
using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Domain.StudentProfiles;

namespace CampusCanteen.Api.Features.StudentProfiles.GetStudentProfile;

public sealed class GetStudentProfileHandler(IStudentProfileRepository repository, IStudentAccountRepository accounts)
    : IQueryHandler<GetStudentProfileQuery, Result<StudentProfileResponse>>
{
    public async Task<Result<StudentProfileResponse>> HandleAsync(
        GetStudentProfileQuery query, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var email = await accounts.FindEmailByIdAsync(query.StudentId, cancellationToken);
        if (email is null)
            return Result<StudentProfileResponse>.Failure(
                Error.NotFound("StudentAccount.NotFound", "The student account does not exist."));

        var profile = await repository.GetAsync(query.StudentId, cancellationToken);
        if (profile is null)
            return Result<StudentProfileResponse>.Failure(
                Error.NotFound("StudentProfile.NotFound", "The student profile does not exist."));

        return Result<StudentProfileResponse>.Success(StudentProfileResponse.From(profile, email));
    }
}
