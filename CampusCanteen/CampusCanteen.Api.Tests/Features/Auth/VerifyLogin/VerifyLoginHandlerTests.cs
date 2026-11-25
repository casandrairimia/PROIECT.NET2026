using CampusCanteen.Api.Domain;
using CampusCanteen.Api.Domain.Auth;
using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Features.Auth.VerifyLogin;
using FluentAssertions;

namespace CampusCanteen.Api.Tests.Features.Auth.VerifyLogin;

public class VerifyLoginHandlerTests
{
    private const string Code = AuthHandlerTestContext.TestCode;
    private static readonly Error SaveConflict = Error.Conflict("Persistence.ConcurrencyConflict", "Conflict.");

    [Theory]
    [InlineData(UserRole.Student)]
    [InlineData(UserRole.CanteenAdmin)]
    [InlineData(UserRole.KitchenStaff)]
    public async Task Given_CorrectCode_When_VerifyingLogin_Then_IssuesTokenWithAccountRole(UserRole role)
    {
        var account = AuthHandlerTestContext.VerifiedAccount(role);
        var context = new AuthHandlerTestContext(accounts: account);
        var challenge = context.AddChallenge(account, OtpPurpose.Login);

        var result = await CreateHandler(context).HandleAsync(new VerifyLoginCommand(challenge.Id, Code));

        result.IsSuccess.Should().BeTrue();
        result.Value.AccessToken.Should().Be($"token:{account.Id}:{role}");
        challenge.IsConsumed.Should().BeTrue();
        context.UnitOfWork.SaveCount.Should().Be(1);
    }

    [Fact]
    public async Task Given_EmailVerificationChallenge_When_VerifyingLogin_Then_ReturnsInvalidChallenge()
    {
        var account = AuthHandlerTestContext.VerifiedAccount();
        var context = new AuthHandlerTestContext(accounts: account);
        var challenge = context.AddChallenge(account, OtpPurpose.EmailVerification);

        var result = await CreateHandler(context).HandleAsync(new VerifyLoginCommand(challenge.Id, Code));

        result.Error.Type.Should().Be(ErrorType.Unauthorized);
        result.Error.Code.Should().Be("Otp.InvalidChallenge");
        challenge.IsConsumed.Should().BeFalse();
    }

    [Fact]
    public async Task Given_ExpiredCode_When_VerifyingLogin_Then_ReturnsExpiredWithoutToken()
    {
        var account = AuthHandlerTestContext.VerifiedAccount();
        var context = new AuthHandlerTestContext(accounts: account);
        var challenge = context.AddChallenge(account, OtpPurpose.Login);
        context.Time.SetUtcNow(challenge.ExpiresAt);

        var result = await CreateHandler(context).HandleAsync(new VerifyLoginCommand(challenge.Id, Code));

        result.Error.Code.Should().Be("Otp.Expired");
        challenge.IsConsumed.Should().BeFalse();
    }

    [Fact]
    public async Task Given_CorrectCodeAndConcurrentSave_When_VerifyingLogin_Then_ReturnsConflictWithoutToken()
    {
        var account = AuthHandlerTestContext.VerifiedAccount();
        var context = new AuthHandlerTestContext(SaveConflict, account);
        var challenge = context.AddChallenge(account, OtpPurpose.Login);

        var result = await CreateHandler(context).HandleAsync(new VerifyLoginCommand(challenge.Id, Code));

        result.Error.Should().Be(SaveConflict);
    }

    private static VerifyLoginHandler CreateHandler(AuthHandlerTestContext context) =>
        new(context.Verifier, context.UnitOfWork, context.Security);
}
