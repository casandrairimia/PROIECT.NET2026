using CampusCanteen.Api.Domain.Common;

namespace CampusCanteen.Api.Domain.Auth;

// One password rule for registration and password reset.
public static class PasswordPolicy
{
    public const int MinLength = 12;
    public const int MaxLength = 128;

    public static Result<bool> Validate(string? password)
    {
        if (password is null || password.Length is < MinLength or > MaxLength)
        {
            return Result<bool>.Failure(Error.Validation(
                "Auth.InvalidPassword",
                "Parola trebuie să aibă între 12 și 128 de caractere."));
        }

        if (!password.Any(char.IsUpper) ||
            !password.Any(character => char.IsPunctuation(character) || char.IsSymbol(character)))
        {
            return Result<bool>.Failure(Error.Validation(
                "Auth.InvalidPassword",
                "Parola trebuie să conțină cel puțin o majusculă și un caracter special (de exemplu, !, @ sau #)."));
        }

        return Result<bool>.Success(true);
    }
}
