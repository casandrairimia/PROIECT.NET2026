using Microsoft.IdentityModel.JsonWebTokens;
using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Domain.Auth;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;

namespace CampusCanteen.Api.Infrastructure.Auth;

public sealed class StudentLoginSecurity(
    IPasswordHasher<string> passwordHasher,
    TimeProvider timeProvider,
    SigningCredentials signingCredentials) : IStudentLoginSecurity
{
    internal const string Issuer = "CampusCanteen";
    internal const string Audience = "CampusCanteen.Api";
    private const string OtpHashUser = "otp";
    private const string UnknownAccountHashUser = "unknown-login";
    private readonly string _unknownAccountPasswordHash =
        passwordHasher.HashPassword(UnknownAccountHashUser, "dummy-password-used-for-timing");

    public bool VerifyPassword(StudentAccount account, string password) =>
        passwordHasher.VerifyHashedPassword(account.Email, account.PasswordHash, password)
            != PasswordVerificationResult.Failed;

    public bool VerifyUnknownAccountPassword(string password) =>
        passwordHasher.VerifyHashedPassword(
            UnknownAccountHashUser, _unknownAccountPasswordHash, password)
        != PasswordVerificationResult.Failed;

    // Salted and slow, like passwords, so a leaked hash does not reveal a 6-digit code quickly.
    public string HashOtp(string code) => passwordHasher.HashPassword(OtpHashUser, code);

    public bool VerifyOtp(string codeHash, string code) =>
        passwordHasher.VerifyHashedPassword(OtpHashUser, codeHash, code) != PasswordVerificationResult.Failed;

    public string IssueAccessToken(Guid studentId, UserRole role = UserRole.Student)
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;
        return new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = Issuer,
            Audience = Audience,
            Claims = new Dictionary<string, object>
            {
                ["sub"] = studentId.ToString(),
                [AuthPolicies.RoleClaimType] = role.ToString()
            },
            IssuedAt = now,
            NotBefore = now,
            Expires = now.AddMinutes(30),
            SigningCredentials = signingCredentials
        });
    }
}
