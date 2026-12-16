using System.Collections.Concurrent;
using CampusCanteen.Api.Common.Auth;

namespace CampusCanteen.Api.Infrastructure.Auth;

/// <summary>
/// Keeps short-lived login lockouts in memory. The request rate limiter separately protects
/// the endpoint by client IP, including attempts against many different email addresses.
/// </summary>
public sealed class LoginAttemptLockout : ILoginAttemptLockout, IDisposable
{
    public const int FailureLimit = 3;
    public static readonly TimeSpan FailureWindow = TimeSpan.FromMinutes(15);
    public static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);

    private readonly ConcurrentDictionary<string, AttemptState> _attempts =
        new(StringComparer.Ordinal);
    private readonly Timer _cleanupTimer;

    public LoginAttemptLockout(TimeProvider timeProvider)
    {
        TimeProvider = timeProvider;
        _cleanupTimer = new Timer(
            _ => CleanupExpiredEntries(),
            null,
            TimeSpan.FromMinutes(1),
            TimeSpan.FromMinutes(1));
    }

    private TimeProvider TimeProvider { get; }

    public TimeSpan? GetRemainingLockout(string normalizedEmail)
    {
        var now = TimeProvider.GetUtcNow();
        while (_attempts.TryGetValue(normalizedEmail, out var state))
        {
            lock (state.Gate)
            {
                if (!IsCurrent(normalizedEmail, state))
                    continue;

                if (state.LockedUntil is not { } lockedUntil)
                    return null;

                if (lockedUntil > now)
                    return lockedUntil - now;

                RemoveCurrent(normalizedEmail, state);
                return null;
            }
        }

        return null;
    }

    public void RegisterFailure(string normalizedEmail)
    {
        while (true)
        {
            var state = _attempts.GetOrAdd(normalizedEmail, _ => new AttemptState());
            lock (state.Gate)
            {
                if (!IsCurrent(normalizedEmail, state))
                    continue;

                var now = TimeProvider.GetUtcNow();
                if (state.LockedUntil is { } lockedUntil && lockedUntil > now)
                    return;

                if (state.LockedUntil is not null ||
                    state.FailureWindowStartedAt is not { } windowStartedAt ||
                    now >= windowStartedAt.Add(FailureWindow))
                {
                    state.FailureCount = 0;
                    state.FailureWindowStartedAt = now;
                    state.LockedUntil = null;
                }

                state.FailureCount++;
                if (state.FailureCount >= FailureLimit)
                {
                    state.FailureCount = 0;
                    state.LockedUntil = now.Add(LockoutDuration);
                    state.FailureWindowStartedAt = null;
                }

                return;
            }
        }
    }

    public void RegisterSuccess(string normalizedEmail) => _attempts.TryRemove(normalizedEmail, out _);

    // The timer keeps old addresses from accumulating when they never attempt another login.
    // Exposed so tests can run the exact same sweep without waiting for wall-clock time.
    public int CleanupExpiredEntries()
    {
        var now = TimeProvider.GetUtcNow();
        var removed = 0;

        foreach (var (email, state) in _attempts)
        {
            lock (state.Gate)
            {
                if (!IsCurrent(email, state) || !IsExpired(state, now))
                    continue;

                if (RemoveCurrent(email, state))
                    removed++;
            }
        }

        return removed;
    }

    public void Dispose() => _cleanupTimer.Dispose();

    private bool IsCurrent(string email, AttemptState state) =>
        _attempts.TryGetValue(email, out var current) && ReferenceEquals(state, current);

    private bool RemoveCurrent(string email, AttemptState state) =>
        ((ICollection<KeyValuePair<string, AttemptState>>)_attempts)
            .Remove(new KeyValuePair<string, AttemptState>(email, state));

    private static bool IsExpired(AttemptState state, DateTimeOffset now) =>
        state.LockedUntil is { } lockedUntil
            ? lockedUntil <= now
            : state.FailureWindowStartedAt is not { } startedAt || startedAt.Add(FailureWindow) <= now;

    private sealed class AttemptState
    {
        public object Gate { get; } = new();
        public int FailureCount { get; set; }
        public DateTimeOffset? FailureWindowStartedAt { get; set; }
        public DateTimeOffset? LockedUntil { get; set; }
    }
}
