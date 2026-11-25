using System.Net.Mail;

namespace CampusCanteen.Api.Infrastructure.Auth;

// Shared checks for accounts created from configuration at startup. Invalid settings stop the
// application, so a typo is noticed immediately instead of producing an account nobody can use.
internal static class SeededAccountRules
{
    public static void ValidateEmail(string email, string settingName)
    {
        if (email.Length > 254 || !MailAddress.TryCreate(email, out var address) || address.Address != email)
            throw new InvalidOperationException($"{settingName} must be a valid email address.");
    }

    // Same rules as registration, so a seeded password is not weaker than a student's.
    public static void ValidatePassword(string password, string settingName)
    {
        if (password.Length is < 12 or > 128 ||
            !password.Any(char.IsUpper) ||
            !password.Any(character => char.IsPunctuation(character) || char.IsSymbol(character)))
        {
            throw new InvalidOperationException(
                $"{settingName} must have 12-128 characters, an uppercase letter and a special character.");
        }
    }
}
