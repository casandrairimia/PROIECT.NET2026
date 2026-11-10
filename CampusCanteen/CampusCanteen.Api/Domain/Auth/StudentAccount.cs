namespace CampusCanteen.Api.Domain.Auth;

public sealed class StudentAccount
{
    private StudentAccount() { }

    public StudentAccount(string email, string passwordHash)
    {
        Id = Guid.NewGuid();
        Email = email.Trim();
        NormalizedEmail = Email.ToUpperInvariant();
        PasswordHash = passwordHash;
    }

    public Guid Id { get; private set; }
    public string Email { get; private set; } = null!;
    public string NormalizedEmail { get; private set; } = null!;
    public string PasswordHash { get; private set; } = null!;
    public DateTimeOffset? EmailVerifiedAt { get; private set; }
    public string? EmailVerificationHash { get; private set; }
    public DateTimeOffset? EmailVerificationExpiresAt { get; private set; }
    public int EmailVerificationAttempts { get; private set; }

}
