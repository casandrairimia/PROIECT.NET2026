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

    public bool VerifyPassword(StudentAccount account, string password) =>
        passwordHasher.VerifyHashedPassword(account.Email, account.PasswordHash, password)
            != PasswordVerificationResult.Failed;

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
