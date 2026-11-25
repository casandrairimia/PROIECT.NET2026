using CampusCanteen.Api.Domain.Common;

namespace CampusCanteen.Api.Domain.Auth;

// One emailed one-time code. Only its hash is stored; it can be used once.
public sealed class OtpChallenge
{
    public const int MaxAttempts = 5;
    public static readonly TimeSpan ResendCooldown = TimeSpan.FromMinutes(1);

    private OtpChallenge() { }

    private OtpChallenge(Guid accountId, OtpPurpose purpose, string codeHash, DateTimeOffset now)
    {
        Id = Guid.NewGuid();
        AccountId = accountId;
        Purpose = purpose;
        CodeHash = codeHash;
        CreatedAt = now;
        ExpiresAt = now + LifetimeFor(purpose);
    }

    public Guid Id { get; private set; }
    public Guid AccountId { get; private set; }
    public OtpPurpose Purpose { get; private set; }
    public string CodeHash { get; private set; } = null!;
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset ExpiresAt { get; private set; }
    public int Attempts { get; private set; }
    public DateTimeOffset? ConsumedAt { get; private set; }

    public bool IsConsumed => ConsumedAt is not null;

    public static TimeSpan LifetimeFor(OtpPurpose purpose) => purpose switch
    {
        OtpPurpose.Login => TimeSpan.FromMinutes(5),
        _ => TimeSpan.FromMinutes(15)
    };

    public static OtpChallenge Create(Guid accountId, OtpPurpose purpose, string codeHash, DateTimeOffset now)
    {
        if (accountId == Guid.Empty)
            throw new ArgumentException("The account id is required.", nameof(accountId));
        ArgumentException.ThrowIfNullOrWhiteSpace(codeHash);

        return new OtpChallenge(accountId, purpose, codeHash, now);
    }

    // A wrong code still changes state (Attempts), so callers must save after a failure too.
    public Result<bool> Verify(bool codeMatches, DateTimeOffset now)
    {
        if (IsConsumed)
            return Failure("Otp.AlreadyUsed", "Codul a fost deja folosit. Cere un cod nou.");
        if (now >= ExpiresAt)
            return Failure("Otp.Expired", "Codul a expirat. Cere un cod nou.");
        if (Attempts >= MaxAttempts)
            return Failure("Otp.TooManyAttempts", "Ai depășit numărul de încercări. Cere un cod nou.");

        if (!codeMatches)
        {
            Attempts++;
            return Failure("Otp.InvalidCode", "Codul introdus nu este corect.");
        }

        ConsumedAt = now;
        return Result<bool>.Success(true);
    }

    public bool CanResend(DateTimeOffset now) => !IsConsumed && now - CreatedAt >= ResendCooldown;

    // Replaced by a newer code; the old one can no longer be used.
    public void Revoke(DateTimeOffset now) => ConsumedAt ??= now;

    private static Result<bool> Failure(string code, string message) =>
        Result<bool>.Failure(Error.Unauthorized(code, message));
}
