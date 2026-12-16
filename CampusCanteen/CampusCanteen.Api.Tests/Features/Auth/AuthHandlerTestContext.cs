using CampusCanteen.Api.Domain.Auth;
using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Features.Auth;
using CampusCanteen.Api.Infrastructure.Auth;
using CampusCanteen.Api.Tests.Fakes;

namespace CampusCanteen.Api.Tests.Features.Auth;

// Wires the auth handlers to hand-written fakes; the emailed code is always TestCode.
internal sealed class AuthHandlerTestContext
{
    public const string TestCode = "123456";
    public const string Password = "Correct-password-1!";
    public static readonly DateTimeOffset Now = new(2026, 11, 23, 8, 0, 0, TimeSpan.Zero);

    public AuthHandlerTestContext(Error? saveFailure = null, params StudentAccount[] accounts)
    {
        Accounts = new FakeStudentAccountRepository(accounts);
        UnitOfWork = new FakeUnitOfWork { SaveFailure = saveFailure };
    }

    public ManualTimeProvider Time { get; } = new(Now);
    public FakeStudentAccountRepository Accounts { get; }
    public FakeOtpChallengeRepository Challenges { get; } = new();
    public FakeUnitOfWork UnitOfWork { get; }
    public RecordingEmailSender Email { get; } = new();
    public FakeLoginSecurity Security { get; } = new();
    public LoginAttemptLockout LoginAttemptLockout => new(Time);

    public OtpChallengeIssuer Issuer => new(
        new FixedOtpGenerator(TestCode), Security, Challenges, UnitOfWork, Email, Time);

    public OtpChallengeVerifier Verifier => new(Challenges, Accounts, Security, UnitOfWork, Time);

    public static StudentAccount VerifiedAccount(UserRole role = UserRole.Student)
    {
        var account = new StudentAccount("ana@student.uaic.ro", Password, role);
        account.MarkEmailVerified(Now.AddDays(-1));
        return account;
    }

    public OtpChallenge AddChallenge(StudentAccount account, OtpPurpose purpose)
    {
        var challenge = OtpChallenge.Create(account.Id, purpose, Security.HashOtp(TestCode), Now);
        Challenges.Add(challenge);
        return challenge;
    }
}
