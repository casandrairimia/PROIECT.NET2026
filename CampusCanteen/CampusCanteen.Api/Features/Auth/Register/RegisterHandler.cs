using System.Net.Mail;
using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Domain.Auth;
using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace CampusCanteen.Api.Features.Auth.Register;

public class RegisterHandler  (CampusCanteenDbContext db,
    IPasswordHasher<string> passwordHasher,
    IEmailVerificationCodes verificationCodes,
    EmailVerificationPolicy emailVerification)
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

        if (emailVerification.Enabled && !verificationCodes.CanDeliver)
            return DeliveryUnavailable();

        var passwordHash = passwordHasher.HashPassword(email, password);
        var account = new StudentAccount(email, passwordHash);
        var code = emailVerification.Enabled ? verificationCodes.Create(account) : null;
        db.StudentAccounts.Add(account);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is SqliteException { SqliteExtendedErrorCode: 2067 })
        {
            return Result<RegisterResponse>.Failure(
                Error.Conflict("Auth.EmailAlreadyExists", "Există deja un cont cu acest email."));
        }

        if (code is not null && !await verificationCodes.SendAsync(account.Email, code, cancellationToken))
            return DeliveryUnavailable();

        return Result<RegisterResponse>.Success(
            new RegisterResponse(account.Id, EmailVerified: false));
    }

    private static Result<RegisterResponse> DeliveryUnavailable() =>
        Result<RegisterResponse>.Failure(
            Error.Unavailable("Auth.EmailDeliveryUnavailable", "Trimiterea codului este indisponibilă."));
}
