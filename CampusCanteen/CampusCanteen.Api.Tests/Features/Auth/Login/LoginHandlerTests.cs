using CampusCanteen.Api.Domain;
using CampusCanteen.Api.Domain.Auth;
using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Infrastructure.Auth;
using CampusCanteen.Api.Features.Auth.Login;
using FluentAssertions;

namespace CampusCanteen.Api.Tests.Features.Auth.Login;

public class LoginHandlerTests
{
    private const string Password = AuthHandlerTestContext.Password;

    [Fact]
    public async Task Given_VerifiedAccountAndCorrectPassword_When_LoggingIn_Then_ReturnsTokenWithoutCode()
    {
        var account = AuthHandlerTestContext.VerifiedAccount();
        var context = new AuthHandlerTestContext(accounts: account);

        var result = await CreateHandler(context).HandleAsync(new LoginCommand(" ANA@student.uaic.ro ", Password));

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be(new LoginResponse($"token:{account.Id}:{UserRole.Student}"));
        context.Challenges.Challenges.Should().BeEmpty();
        context.Email.Sent.Should().BeEmpty();
        context.UnitOfWork.SaveCount.Should().Be(0);
    }

    [Theory]
    [InlineData(UserRole.KitchenStaff)]
    [InlineData(UserRole.CanteenAdmin)]
    public async Task Given_StaffAccount_When_LoggingIn_Then_TokenCarriesRole(UserRole role)
    {
        var account = new StudentAccount("staff@uaic.ro", Password, role);
        account.MarkEmailVerified(AuthHandlerTestContext.Now);
        var context = new AuthHandlerTestContext(accounts: account);

        var result = await CreateHandler(context).HandleAsync(new LoginCommand(account.Email, Password));

        result.Value.AccessToken.Should().Be($"token:{account.Id}:{role}");
    }

    [Theory]
    [InlineData(null, Password)]
    [InlineData("  ", Password)]
    [InlineData("ana@student.uaic.ro", null)]
    [InlineData("ana@student.uaic.ro", "")]
    public async Task Given_MissingCredentials_When_LoggingIn_Then_ReturnsValidation(string? email, string? password)
    {
        var context = new AuthHandlerTestContext(accounts: AuthHandlerTestContext.VerifiedAccount());

        var result = await CreateHandler(context).HandleAsync(new LoginCommand(email, password));

        result.Error.Type.Should().Be(ErrorType.Validation);
        result.Error.Code.Should().Be("Auth.InvalidLogin");
        context.Challenges.Challenges.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_TooLongEmail_When_LoggingIn_Then_ReturnsValidation()
    {
        var context = new AuthHandlerTestContext();

        var result = await CreateHandler(context).HandleAsync(new LoginCommand(new string('a', 255), Password));

        result.Error.Code.Should().Be("Auth.InvalidLogin");
    }

    [Fact]
    public async Task Given_TooLongPassword_When_LoggingIn_Then_ReturnsValidation()
    {
        var context = new AuthHandlerTestContext();

        var result = await CreateHandler(context).HandleAsync(new LoginCommand("ana@student.uaic.ro", new string('a', 129)));

        result.Error.Code.Should().Be("Auth.InvalidLogin");
    }

    [Fact]
    public async Task Given_UnknownEmail_When_LoggingIn_Then_ReturnsLoginDenied()
    {
        var context = new AuthHandlerTestContext();

        var result = await CreateHandler(context).HandleAsync(new LoginCommand("nobody@student.uaic.ro", Password));

        result.Error.Type.Should().Be(ErrorType.Unauthorized);
        result.Error.Code.Should().Be("Auth.LoginDenied");
        context.Security.UnknownAccountPasswordChecks.Should().Be(1);
    }

    [Fact]
    public async Task Given_ThreeFailedAttempts_When_LoggingIn_Then_TemporarilyLocksAccount()
    {
        var account = AuthHandlerTestContext.VerifiedAccount();
        var context = new AuthHandlerTestContext(accounts: account);
        var handler = CreateHandler(context);

        for (var attempt = 0; attempt < LoginAttemptLockout.FailureLimit; attempt++)
        {
            var failed = await handler.HandleAsync(
                new LoginCommand(account.Email, "Wrong-password-1!"));
            failed.Error.Code.Should().Be("Auth.LoginDenied");
        }

        var locked = await handler.HandleAsync(new LoginCommand(account.Email, Password));
        locked.Error.Type.Should().Be(ErrorType.TooManyRequests);
        locked.Error.Code.Should().Be("Auth.LoginLocked");
        locked.Error.RetryAfterSeconds.Should().Be(900);
        context.Accounts.FindByEmailCallCount.Should().Be(LoginAttemptLockout.FailureLimit);
        context.Security.PasswordChecks.Should().Be(LoginAttemptLockout.FailureLimit);

        context.Time.SetUtcNow(context.Time.GetUtcNow().Add(LoginAttemptLockout.LockoutDuration));
        var afterLockout = await handler.HandleAsync(new LoginCommand(account.Email, Password));

        afterLockout.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task Given_WrongPassword_When_LoggingIn_Then_ReturnsLoginDeniedWithoutEmail()
    {
        var context = new AuthHandlerTestContext(accounts: AuthHandlerTestContext.VerifiedAccount());

        var result = await CreateHandler(context).HandleAsync(new LoginCommand("ana@student.uaic.ro", "Wrong-password-1!"));

        result.Error.Code.Should().Be("Auth.LoginDenied");
        context.Email.Sent.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_UnverifiedAccount_When_LoggingIn_Then_ReturnsForbiddenWithoutCode()
    {
        var account = new StudentAccount("ana@student.uaic.ro", Password);
        var context = new AuthHandlerTestContext(accounts: account);

        var result = await CreateHandler(context).HandleAsync(new LoginCommand("ana@student.uaic.ro", Password));

        result.Error.Type.Should().Be(ErrorType.Forbidden);
        result.Error.Code.Should().Be("Auth.EmailNotVerified");
        context.Challenges.Challenges.Should().BeEmpty();
        context.Email.Sent.Should().BeEmpty();
    }

    private static LoginHandler CreateHandler(AuthHandlerTestContext context) =>
        new(context.Accounts, context.Security, context.LoginAttemptLockout);
}
