using CampusCanteen.Api.Domain;
using CampusCanteen.Api.Domain.Auth;
using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Features.Auth.ResetPassword;
using FluentAssertions;
using Microsoft.AspNetCore.Identity;

namespace CampusCanteen.Api.Tests.Features.Auth.ResetPassword;

public class ResetPasswordHandlerTests
{
    private const string Code = AuthHandlerTestContext.TestCode;
    private const string NewPassword = "Parola-noua-123!";
    private static readonly PasswordHasher<string> Hasher = new();

    [Fact]
    public async Task Given_CorrectCodeAndStrongPassword_When_ResettingPassword_Then_StoresNewHashAndConsumesCode()
    {
        var account = AuthHandlerTestContext.VerifiedAccount();
        var context = new AuthHandlerTestContext(accounts: account);
        var challenge = context.AddChallenge(account, OtpPurpose.PasswordChange);

        var result = await CreateHandler(context).HandleAsync(
            new ResetPasswordCommand(challenge.Id, Code, NewPassword));

        result.IsSuccess.Should().BeTrue();
        Hasher.VerifyHashedPassword(account.Email, account.PasswordHash, NewPassword)
            .Should().NotBe(PasswordVerificationResult.Failed);
        challenge.IsConsumed.Should().BeTrue();
        context.UnitOfWork.SaveCount.Should().Be(1);
    }

    [Fact]
    public async Task Given_WeakPassword_When_ResettingPassword_Then_ReturnsValidationAndKeepsCodeUsable()
    {
        var account = AuthHandlerTestContext.VerifiedAccount();
        var context = new AuthHandlerTestContext(accounts: account);
        var challenge = context.AddChallenge(account, OtpPurpose.PasswordChange);

        var result = await CreateHandler(context).HandleAsync(
            new ResetPasswordCommand(challenge.Id, Code, "slaba"));

        result.Error.Type.Should().Be(ErrorType.Validation);
        result.Error.Code.Should().Be("Auth.InvalidPassword");
        account.PasswordHash.Should().Be(AuthHandlerTestContext.Password);
        challenge.IsConsumed.Should().BeFalse();
        challenge.Attempts.Should().Be(0);
        context.UnitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task Given_WrongCode_When_ResettingPassword_Then_ReturnsUnauthorizedAndKeepsPassword()
    {
        var account = AuthHandlerTestContext.VerifiedAccount();
        var context = new AuthHandlerTestContext(accounts: account);
        var challenge = context.AddChallenge(account, OtpPurpose.PasswordChange);

        var result = await CreateHandler(context).HandleAsync(
            new ResetPasswordCommand(challenge.Id, "000000", NewPassword));

        result.Error.Type.Should().Be(ErrorType.Unauthorized);
        account.PasswordHash.Should().Be(AuthHandlerTestContext.Password);
        challenge.Attempts.Should().Be(1);
        challenge.IsConsumed.Should().BeFalse();
    }

    [Fact]
    public async Task Given_LoginChallenge_When_ResettingPassword_Then_ReturnsInvalidChallenge()
    {
        var account = AuthHandlerTestContext.VerifiedAccount();
        var context = new AuthHandlerTestContext(accounts: account);
        var challenge = context.AddChallenge(account, OtpPurpose.Login);

        var result = await CreateHandler(context).HandleAsync(
            new ResetPasswordCommand(challenge.Id, Code, NewPassword));

        result.Error.Code.Should().Be("Otp.InvalidChallenge");
        account.PasswordHash.Should().Be(AuthHandlerTestContext.Password);
        challenge.IsConsumed.Should().BeFalse();
    }

    [Fact]
    public async Task Given_ExpiredCode_When_ResettingPassword_Then_ReturnsExpiredAndKeepsPassword()
    {
        var account = AuthHandlerTestContext.VerifiedAccount();
        var context = new AuthHandlerTestContext(accounts: account);
        var challenge = context.AddChallenge(account, OtpPurpose.PasswordChange);
        context.Time.SetUtcNow(challenge.ExpiresAt);

        var result = await CreateHandler(context).HandleAsync(
            new ResetPasswordCommand(challenge.Id, Code, NewPassword));

        result.Error.Code.Should().Be("Otp.Expired");
        account.PasswordHash.Should().Be(AuthHandlerTestContext.Password);
    }

    [Fact]
    public async Task Given_MissingChallenge_When_ResettingPassword_Then_ReturnsValidationError()
    {
        var context = new AuthHandlerTestContext();

        var result = await CreateHandler(context).HandleAsync(
            new ResetPasswordCommand(null, Code, NewPassword));

        result.Error.Type.Should().Be(ErrorType.Validation);
        result.Error.Code.Should().Be("Otp.InvalidInput");
    }

    [Fact]
    public async Task Given_SaveConflict_When_ResettingPassword_Then_ReturnsConflict()
    {
        var account = AuthHandlerTestContext.VerifiedAccount();
        var conflict = Error.Conflict("Persistence.ConcurrencyConflict", "Conflict.");
        var context = new AuthHandlerTestContext(conflict, account);
        var challenge = context.AddChallenge(account, OtpPurpose.PasswordChange);

        var result = await CreateHandler(context).HandleAsync(
            new ResetPasswordCommand(challenge.Id, Code, NewPassword));

        result.Error.Should().Be(conflict);
    }

    [Fact]
    public async Task Given_CancelledToken_When_ResettingPassword_Then_Throws()
    {
        var context = new AuthHandlerTestContext();
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        var act = () => CreateHandler(context).HandleAsync(
            new ResetPasswordCommand(Guid.NewGuid(), Code, NewPassword), cancellation.Token);

        await act.Should().ThrowAsync<OperationCanceledException>();
    }

    private static ResetPasswordHandler CreateHandler(AuthHandlerTestContext context) =>
        new(context.Verifier, Hasher, context.UnitOfWork);
}
