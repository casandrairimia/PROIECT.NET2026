using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Domain.Auth;
using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Domain.StudentProfiles;

namespace CampusCanteen.Api.Features.StudentProfiles.CreateStudentProfile;

public sealed class CreateStudentProfileHandler(IStudentProfileRepository repository, IStudentAccountRepository accounts)
    : ICommandHandler<CreateStudentProfileCommand, Result<StudentProfileResponse>>
{
    public async Task<Result<StudentProfileResponse>> HandleAsync(
        CreateStudentProfileCommand command, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var email = await accounts.FindEmailByIdAsync(command.StudentId, cancellationToken);
        if (email is null)
            return Result<StudentProfileResponse>.Failure(
                Error.NotFound("StudentAccount.NotFound", "The student account does not exist."));

        var created = StudentProfile.Create(command.StudentId, command.Data);
        if (created.IsFailure)
            return Result<StudentProfileResponse>.Failure(created.Error);

        var profile = created.Value;
        var saved = await repository.AddAsync(profile, cancellationToken);
        if (saved.IsFailure)
            return Result<StudentProfileResponse>.Failure(saved.Error);

        return Result<StudentProfileResponse>.Success(StudentProfileResponse.From(profile, email));
    }
}
