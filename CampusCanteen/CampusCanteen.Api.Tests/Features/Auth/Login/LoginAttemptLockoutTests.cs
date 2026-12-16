using CampusCanteen.Api.Features.Auth.Login;
using CampusCanteen.Api.Infrastructure.Auth;
using CampusCanteen.Api.Tests.Fakes;
using CampusCanteen.Api.Tests.Features.Auth;
using FluentAssertions;

namespace CampusCanteen.Api.Tests.Features.Auth.Login;

public sealed class LoginAttemptLockoutTests
{
    [Fact]
    public void GivenExpiredFailureWindow_WhenCleaningEntries_ThenRemovesTheEmail()
    {
        var time = new ManualTimeProvider(AuthHandlerTestContext.Now);
        using var lockout = new LoginAttemptLockout(time);
        lockout.RegisterFailure("ANA@STUDENT.UAIC.RO");
        time.SetUtcNow(time.GetUtcNow().Add(LoginAttemptLockout.FailureWindow));

        var removed = lockout.CleanupExpiredEntries();

        removed.Should().Be(1);
    }

    [Fact]
    public void GivenExpiredLockout_WhenCleaningEntries_ThenRemovesTheEmail()
    {
        var time = new ManualTimeProvider(AuthHandlerTestContext.Now);
        using var lockout = new LoginAttemptLockout(time);
        for (var attempt = 0; attempt < LoginAttemptLockout.FailureLimit; attempt++)
            lockout.RegisterFailure("ANA@STUDENT.UAIC.RO");
        time.SetUtcNow(time.GetUtcNow().Add(LoginAttemptLockout.LockoutDuration));

        var removed = lockout.CleanupExpiredEntries();

        removed.Should().Be(1);
    }
}
