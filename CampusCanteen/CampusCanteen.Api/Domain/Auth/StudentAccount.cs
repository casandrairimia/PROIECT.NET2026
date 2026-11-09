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

    public void SetEmailVerificationCode(string hash, DateTimeOffset expiresAt)
    {
        EmailVerificationHash = hash;
        EmailVerificationExpiresAt = expiresAt;
        EmailVerificationAttempts = 0;
    }

    public bool CanVerifyEmail(DateTimeOffset now) =>
        EmailVerifiedAt is null && EmailVerificationHash is not null &&
        EmailVerificationExpiresAt > now && EmailVerificationAttempts < 5;

    public void RecordEmailVerificationAttempt(bool matches, DateTimeOffset now)
    {
        if (!CanVerifyEmail(now))
            return;

        EmailVerificationAttempts++;
        if (matches)
            EmailVerifiedAt = now;

        if (matches || EmailVerificationAttempts == 5)
            EmailVerificationHash = null;

        if (matches)
        {
            EmailVerificationExpiresAt = null;
        }
    }
}
