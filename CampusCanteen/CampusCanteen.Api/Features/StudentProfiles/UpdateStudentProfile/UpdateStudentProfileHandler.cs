using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Domain.Auth;
using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Domain.StudentProfiles;

namespace CampusCanteen.Api.Features.StudentProfiles.UpdateStudentProfile;

public sealed class UpdateStudentProfileHandler(IStudentProfileRepository repository, IStudentAccountRepository accounts)
    : ICommandHandler<UpdateStudentProfileCommand, Result<StudentProfileResponse>>
{
    public async Task<Result<StudentProfileResponse>> HandleAsync(
        UpdateStudentProfileCommand command, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var email = await accounts.FindEmailByIdAsync(command.StudentId, cancellationToken);
        if (email is null)
            return Result<StudentProfileResponse>.Failure(
                Error.NotFound("StudentAccount.NotFound", "The student account does not exist."));

        var profile = await repository.GetForUpdateAsync(command.StudentId, cancellationToken);
        if (profile is null)
            return Result<StudentProfileResponse>.Failure(
                Error.NotFound("StudentProfile.NotFound", "The student profile does not exist."));

        var changed = profile.Update(command.Data);
        if (changed.IsFailure)
            return Result<StudentProfileResponse>.Failure(changed.Error);

        var saved = await repository.UpdateAsync(profile, cancellationToken);
        if (saved.IsFailure)
            return Result<StudentProfileResponse>.Failure(saved.Error);

        return Result<StudentProfileResponse>.Success(StudentProfileResponse.From(profile, email));
    }
}
