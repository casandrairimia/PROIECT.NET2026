using System.Net.Mail;
using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Domain.Auth;
using CampusCanteen.Api.Domain.Common;
using Microsoft.AspNetCore.Identity;

namespace CampusCanteen.Api.Features.Auth.Register;

public sealed class RegisterHandler(
    IStudentAccountRepository accounts,
    IPasswordHasher<string> passwordHasher,
    OtpChallengeIssuer otpIssuer)
    : ICommandHandler<RegisterCommand, Result<RegisterResponse>>
{
    public async Task<Result<RegisterResponse>> HandleAsync(
        RegisterCommand command,
        CancellationToken cancellationToken = default)
    {
        var email = command.Email?.Trim();
        if (string.IsNullOrEmpty(email) ||
            email.Length > 254 ||
            !MailAddress.TryCreate(email, out var address) ||
            address.Address != email)
        {
            return Result<RegisterResponse>.Failure(
                Error.Validation("Auth.InvalidEmail", "Introdu o adresă de email validă."));
        }

        if (!string.Equals(address.Host, "student.uaic.ro", StringComparison.OrdinalIgnoreCase))
        {
            return Result<RegisterResponse>.Failure(
                Error.Validation("Auth.InvalidEmailDomain", "Folosește o adresă de email @student.uaic.ro."));
        }

        var password = command.Password;
        if (password is null || password.Length is < 12 or > 128)
        {
            return Result<RegisterResponse>.Failure(
                Error.Validation(
                    "Auth.InvalidPassword",
                    "Parola trebuie să aibă între 12 și 128 de caractere."));
        }

        if (!password.Any(char.IsUpper) ||
            !password.Any(character => char.IsPunctuation(character) || char.IsSymbol(character)))
        {
            return Result<RegisterResponse>.Failure(
                Error.Validation(
                    "Auth.InvalidPassword",
                    "Parola trebuie să conțină cel puțin o majusculă și un caracter special (de exemplu, !, @ sau #)."));
        }

        var passwordHash = passwordHasher.HashPassword(email, password);
        var account = new StudentAccount(email, passwordHash);
        var saved = await accounts.AddAsync(account, cancellationToken);
        if (saved.IsFailure)
            return Result<RegisterResponse>.Failure(saved.Error);

        var challenge = await otpIssuer.IssueAsync(account, OtpPurpose.EmailVerification, cancellationToken);
        if (challenge.IsFailure)
            return Result<RegisterResponse>.Failure(challenge.Error);

        return Result<RegisterResponse>.Success(new RegisterResponse(
            account.Id, EmailVerified: false, challenge.Value.Id, challenge.Value.ExpiresAt));
    }
}
