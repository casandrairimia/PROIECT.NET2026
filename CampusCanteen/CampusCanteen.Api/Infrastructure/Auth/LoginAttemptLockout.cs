using System.Collections.Concurrent;
using CampusCanteen.Api.Common.Auth;

namespace CampusCanteen.Api.Infrastructure.Auth;

/// <summary>
/// Keeps short-lived login lockouts in memory. The request rate limiter separately protects
/// the endpoint by client IP, including attempts against many different email addresses.
/// </summary>
public sealed class LoginAttemptLockout(TimeProvider timeProvider) : ILoginAttemptLockout
{
    public const int FailureLimit = 3;
    public static readonly TimeSpan FailureWindow = TimeSpan.FromMinutes(15);
    public static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);

    private readonly ConcurrentDictionary<string, AttemptState> _attempts =
        new(StringComparer.Ordinal);

    public TimeSpan? GetRemainingLockout(string normalizedEmail)
    {
        var now = timeProvider.GetUtcNow();
        if (!_attempts.TryGetValue(normalizedEmail, out var state))
            return null;

        lock (state.Gate)
        {
            if (state.LockedUntil is not { } lockedUntil)
                return null;

            if (lockedUntil > now)
                return lockedUntil - now;

            state.LockedUntil = null;
            state.FailureCount = 0;
            state.FailureWindowStartedAt = null;
            return null;
        }
    }

    public void RegisterFailure(string normalizedEmail)
    {
        var state = _attempts.GetOrAdd(normalizedEmail, _ => new AttemptState());
        lock (state.Gate)
        {
            var now = timeProvider.GetUtcNow();
            if (state.LockedUntil is { } lockedUntil && lockedUntil > now)
                return;

            if (state.FailureWindowStartedAt is not { } windowStartedAt ||
                now >= windowStartedAt.Add(FailureWindow))
            {
                state.FailureCount = 0;
                state.FailureWindowStartedAt = now;
            }

            state.FailureCount++;
            if (state.FailureCount >= FailureLimit)
            {
                state.FailureCount = 0;
                state.LockedUntil = now.Add(LockoutDuration);
                state.FailureWindowStartedAt = null;
            }
        }
    }

    public void RegisterSuccess(string normalizedEmail) => _attempts.TryRemove(normalizedEmail, out _);

    private sealed class AttemptState
    {
        public object Gate { get; } = new();
        public int FailureCount { get; set; }
        public DateTimeOffset? FailureWindowStartedAt { get; set; }
        public DateTimeOffset? LockedUntil { get; set; }
    }
}
