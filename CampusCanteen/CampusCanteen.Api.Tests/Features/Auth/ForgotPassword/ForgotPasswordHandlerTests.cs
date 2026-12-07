using CampusCanteen.Api.Domain;
using CampusCanteen.Api.Domain.Auth;
using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Features.Auth.ForgotPassword;
using FluentAssertions;

namespace CampusCanteen.Api.Tests.Features.Auth.ForgotPassword;

public class ForgotPasswordHandlerTests
{
    [Fact]
    public async Task Given_VerifiedAccount_When_ForgettingPassword_Then_EmailsResetCode()
    {
        var account = AuthHandlerTestContext.VerifiedAccount();
        var context = new AuthHandlerTestContext(accounts: account);

        var result = await CreateHandler(context).HandleAsync(new ForgotPasswordCommand(" ANA@student.uaic.ro "));

        result.IsSuccess.Should().BeTrue();
        var challenge = context.Challenges.Challenges.Should().ContainSingle().Which;
        challenge.Purpose.Should().Be(OtpPurpose.PasswordChange);
        challenge.AccountId.Should().Be(account.Id);
        result.Value.Should().Be(new ForgotPasswordResponse(challenge.Id, challenge.ExpiresAt));
        var email = context.Email.Sent.Should().ContainSingle().Which;
        email.To.Should().Be(account.Email);
        email.Subject.Should().Be("Resetarea parolei CampusCanteen");
        email.Body.Should().Contain(AuthHandlerTestContext.TestCode);
        account.PasswordHash.Should().Be(AuthHandlerTestContext.Password);
    }

    [Fact]
    public async Task Given_UnknownEmail_When_ForgettingPassword_Then_ReturnsSameShapeWithoutEmail()
    {
        var context = new AuthHandlerTestContext();

        var result = await CreateHandler(context).HandleAsync(new ForgotPasswordCommand("nimeni@student.uaic.ro"));

        result.IsSuccess.Should().BeTrue();
        result.Value.ChallengeId.Should().NotBeEmpty();
        result.Value.ExpiresAt.Should().Be(
            AuthHandlerTestContext.Now + OtpChallenge.LifetimeFor(OtpPurpose.PasswordChange));
        context.Challenges.Challenges.Should().BeEmpty();
        context.Email.Sent.Should().BeEmpty();
        context.UnitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task Given_UnverifiedAccount_When_ForgettingPassword_Then_SendsNoCode()
    {
        var account = new StudentAccount("ana@student.uaic.ro", AuthHandlerTestContext.Password);
        var context = new AuthHandlerTestContext(accounts: account);

        var result = await CreateHandler(context).HandleAsync(new ForgotPasswordCommand(account.Email));

        result.IsSuccess.Should().BeTrue();
        context.Challenges.Challenges.Should().BeEmpty();
        context.Email.Sent.Should().BeEmpty();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Given_MissingEmail_When_ForgettingPassword_Then_ReturnsValidationError(string? email)
    {
        var context = new AuthHandlerTestContext();

        var result = await CreateHandler(context).HandleAsync(new ForgotPasswordCommand(email));

        result.Error.Type.Should().Be(ErrorType.Validation);
        result.Error.Code.Should().Be("Auth.InvalidEmail");
        context.Email.Sent.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_TooLongEmail_When_ForgettingPassword_Then_ReturnsValidationError()
    {
        var context = new AuthHandlerTestContext();
        var email = new string('a', 247) + "@uaic.ro";

        var result = await CreateHandler(context).HandleAsync(new ForgotPasswordCommand(email));

        result.Error.Code.Should().Be("Auth.InvalidEmail");
    }

    [Fact]
    public async Task Given_SaveConflict_When_ForgettingPassword_Then_ReturnsConflictWithoutEmail()
    {
        var account = AuthHandlerTestContext.VerifiedAccount();
        var conflict = Error.Conflict("Persistence.ConcurrencyConflict", "Conflict.");
        var context = new AuthHandlerTestContext(conflict, account);

        var result = await CreateHandler(context).HandleAsync(new ForgotPasswordCommand(account.Email));

        result.Error.Should().Be(conflict);
        context.Email.Sent.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_CancelledToken_When_ForgettingPassword_Then_Throws()
    {
        var context = new AuthHandlerTestContext();
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        var act = () => CreateHandler(context).HandleAsync(
            new ForgotPasswordCommand("ana@student.uaic.ro"), cancellation.Token);

        await act.Should().ThrowAsync<OperationCanceledException>();
    }

    private static ForgotPasswordHandler CreateHandler(AuthHandlerTestContext context) =>
        new(context.Accounts, context.Issuer, context.Time);
}
