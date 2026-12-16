using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Domain.Auth;
using CampusCanteen.Api.Domain.Common;

namespace CampusCanteen.Api.Tests.Fakes;

public sealed class FakeStudentAccountRepository(params StudentAccount[] accounts) : IStudentAccountRepository
{
    private readonly List<StudentAccount> _accounts = [.. accounts];

    public Error? AddFailure { get; init; }
    public int FindByEmailCallCount { get; private set; }
    public IReadOnlyList<StudentAccount> Accounts => _accounts;

    public Task<Result<bool>> AddAsync(StudentAccount account, CancellationToken cancellationToken)
    {
        if (AddFailure is not null)
            return Task.FromResult(Result<bool>.Failure(AddFailure));

        _accounts.Add(account);
        return Task.FromResult(Result<bool>.Success(true));
    }

    public Task<string?> FindEmailByIdAsync(Guid studentId, CancellationToken cancellationToken) =>
        Task.FromResult(_accounts.SingleOrDefault(account => account.Id == studentId)?.Email);

    public Task<StudentAccount?> FindByEmailAsync(string email, CancellationToken cancellationToken)
    {
        FindByEmailCallCount++;
        return Task.FromResult(_accounts.SingleOrDefault(
            account => account.NormalizedEmail == email.Trim().ToUpperInvariant()));
    }

    public Task<StudentAccount?> FindByIdForUpdateAsync(Guid id, CancellationToken cancellationToken) =>
        Task.FromResult(_accounts.SingleOrDefault(account => account.Id == id));
}

public sealed class FakeOtpChallengeRepository(params OtpChallenge[] challenges) : IOtpChallengeRepository
{
    private readonly List<OtpChallenge> _challenges = [.. challenges];

    public IReadOnlyList<OtpChallenge> Challenges => _challenges;

    public void Add(OtpChallenge challenge) => _challenges.Add(challenge);

    public Task<OtpChallenge?> GetForUpdateAsync(Guid id, CancellationToken cancellationToken) =>
        Task.FromResult(_challenges.SingleOrDefault(challenge => challenge.Id == id));
}

public sealed class FakeUnitOfWork : IUnitOfWork
{
    public Error? SaveFailure { get; init; }
    public int SaveCount { get; private set; }

    public Task<Result<Unit>> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        if (SaveFailure is not null)
            return Task.FromResult(Result<Unit>.Failure(SaveFailure));

        SaveCount++;
        return Task.FromResult(Result<Unit>.Success(Unit.Value));
    }
}

public sealed record SentEmail(string To, string Subject, string Body);

public sealed class RecordingEmailSender : IEmailSender
{
    private readonly List<SentEmail> _sent = [];
    private readonly System.Threading.Channels.Channel<SentEmail> _channel =
        System.Threading.Channels.Channel.CreateUnbounded<SentEmail>();
    private readonly object _gate = new();

    public IReadOnlyList<SentEmail> Sent
    {
        get
        {
            lock (_gate)
                return _sent.ToArray();
        }
    }

    public ValueTask<SentEmail> ReadNextAsync(CancellationToken cancellationToken = default) =>
        _channel.Reader.ReadAsync(cancellationToken);

    public Task SendAsync(string to, string subject, string body, CancellationToken cancellationToken)
    {
        var sent = new SentEmail(to, subject, body);
        lock (_gate)
            _sent.Add(sent);
        _channel.Writer.TryWrite(sent);
        return Task.CompletedTask;
    }
}

public sealed class FixedOtpGenerator(string code) : IOtpGenerator
{
    public string Generate() => code;
}

// Deterministic stand-in for hashing and tokens: the hash and token encode their inputs.
public sealed class FakeLoginSecurity : IStudentLoginSecurity
{
    public int UnknownAccountPasswordChecks { get; private set; }
    public int PasswordChecks { get; private set; }

    public bool VerifyPassword(StudentAccount account, string password)
    {
        PasswordChecks++;
        return account.PasswordHash == password;
    }

    public bool VerifyUnknownAccountPassword(string password)
    {
        UnknownAccountPasswordChecks++;
        return false;
    }

    public string IssueAccessToken(Guid studentId, UserRole role = UserRole.Student) => $"token:{studentId}:{role}";

    public string HashOtp(string code) => $"hash:{code}";

    public bool VerifyOtp(string codeHash, string code) => codeHash == HashOtp(code);
}
