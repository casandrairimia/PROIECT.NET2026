using CampusCanteen.Api.Domain;
using CampusCanteen.Api.Domain.Auth;
using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Features.Auth.ResendOtp;
using FluentAssertions;

namespace CampusCanteen.Api.Tests.Features.Auth.ResendOtp;

public class ResendOtpHandlerTests
{
    private static readonly Error SaveConflict = Error.Conflict("Persistence.ConcurrencyConflict", "Conflict.");

    [Theory]
    [InlineData(OtpPurpose.Login)]
    [InlineData(OtpPurpose.EmailVerification)]
    public async Task Given_CooldownPassed_When_Resending_Then_RevokesOldCodeAndEmailsNewOne(OtpPurpose purpose)
    {
        var account = AuthHandlerTestContext.VerifiedAccount();
        var context = new AuthHandlerTestContext(accounts: account);
        var previous = context.AddChallenge(account, purpose);
        var resentAt = AuthHandlerTestContext.Now.AddMinutes(1);
        context.Time.SetUtcNow(resentAt);

        var result = await CreateHandler(context).HandleAsync(new ResendOtpCommand(previous.Id));

        result.IsSuccess.Should().BeTrue();
        var issued = context.Challenges.Challenges.Should().HaveCount(2).And.ContainSingle(c => !c.IsConsumed).Which;
        result.Value.Should().Be(new ResendOtpResponse(issued.Id, resentAt + OtpChallenge.LifetimeFor(purpose)));
        issued.Purpose.Should().Be(purpose);
        previous.ConsumedAt.Should().Be(resentAt);
        context.Email.Sent.Should().ContainSingle().Which.To.Should().Be(account.Email);
        context.Email.Sent[0].Body.Should().Contain(AuthHandlerTestContext.TestCode);
    }

    [Fact]
    public async Task Given_MissingChallengeId_When_Resending_Then_ReturnsValidation()
    {
        var context = new AuthHandlerTestContext();

        var result = await CreateHandler(context).HandleAsync(new ResendOtpCommand(null));

        result.Error.Type.Should().Be(ErrorType.Validation);
        result.Error.Code.Should().Be("Otp.InvalidInput");
    }

    [Fact]
    public async Task Given_EmptyChallengeId_When_Resending_Then_ReturnsValidation()
    {
        var context = new AuthHandlerTestContext();

        var result = await CreateHandler(context).HandleAsync(new ResendOtpCommand(Guid.Empty));

        result.Error.Code.Should().Be("Otp.InvalidInput");
    }

    [Fact]
    public async Task Given_UnknownChallenge_When_Resending_Then_ReturnsNotFoundWithoutEmail()
    {
        var context = new AuthHandlerTestContext();

        var result = await CreateHandler(context).HandleAsync(new ResendOtpCommand(Guid.NewGuid()));

        result.Error.Type.Should().Be(ErrorType.NotFound);
        result.Error.Code.Should().Be("Otp.NotFound");
        context.Email.Sent.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_ChallengeOfDeletedAccount_When_Resending_Then_ReturnsNotFound()
    {
        var context = new AuthHandlerTestContext();
        var previous = context.AddChallenge(new StudentAccount("gone@student.uaic.ro", "hash"), OtpPurpose.Login);
        context.Time.SetUtcNow(AuthHandlerTestContext.Now.AddMinutes(1));

        var result = await CreateHandler(context).HandleAsync(new ResendOtpCommand(previous.Id));

        result.Error.Code.Should().Be("Otp.NotFound");
        previous.IsConsumed.Should().BeFalse();
    }

    [Fact]
    public async Task Given_UsedCode_When_Resending_Then_ReturnsAlreadyUsed()
    {
        var account = AuthHandlerTestContext.VerifiedAccount();
        var context = new AuthHandlerTestContext(accounts: account);
        var previous = context.AddChallenge(account, OtpPurpose.Login);
        previous.Verify(codeMatches: true, AuthHandlerTestContext.Now);
        context.Time.SetUtcNow(AuthHandlerTestContext.Now.AddMinutes(1));

        var result = await CreateHandler(context).HandleAsync(new ResendOtpCommand(previous.Id));

        result.Error.Type.Should().Be(ErrorType.Conflict);
        result.Error.Code.Should().Be("Otp.AlreadyUsed");
        context.Challenges.Challenges.Should().ContainSingle();
    }

    [Fact]
    public async Task Given_CooldownNotPassed_When_Resending_Then_ReturnsTooSoonWithoutEmail()
    {
        var account = AuthHandlerTestContext.VerifiedAccount();
        var context = new AuthHandlerTestContext(accounts: account);
        var previous = context.AddChallenge(account, OtpPurpose.Login);
        context.Time.SetUtcNow(AuthHandlerTestContext.Now.AddSeconds(59));

        var result = await CreateHandler(context).HandleAsync(new ResendOtpCommand(previous.Id));

        result.Error.Type.Should().Be(ErrorType.Conflict);
        result.Error.Code.Should().Be("Otp.ResendTooSoon");
        previous.IsConsumed.Should().BeFalse();
        context.Email.Sent.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_ConcurrentSave_When_Resending_Then_ReturnsConflictWithoutEmail()
    {
        var account = AuthHandlerTestContext.VerifiedAccount();
        var context = new AuthHandlerTestContext(SaveConflict, account);
        var previous = context.AddChallenge(account, OtpPurpose.Login);
        context.Time.SetUtcNow(AuthHandlerTestContext.Now.AddMinutes(1));

        var result = await CreateHandler(context).HandleAsync(new ResendOtpCommand(previous.Id));

        result.Error.Should().Be(SaveConflict);
        context.Email.Sent.Should().BeEmpty();
    }

    private static ResendOtpHandler CreateHandler(AuthHandlerTestContext context) =>
        new(context.Challenges, context.Accounts, context.Issuer, context.Time);
}
