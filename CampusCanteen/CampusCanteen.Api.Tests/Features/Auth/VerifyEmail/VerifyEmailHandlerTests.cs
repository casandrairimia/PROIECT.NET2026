using CampusCanteen.Api.Domain;
using CampusCanteen.Api.Domain.Auth;
using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Features.Auth.VerifyEmail;
using FluentAssertions;

namespace CampusCanteen.Api.Tests.Features.Auth.VerifyEmail;

public class VerifyEmailHandlerTests
{
    private const string Code = AuthHandlerTestContext.TestCode;

    [Fact]
    public async Task Given_CorrectCode_When_VerifyingEmail_Then_MarksEmailVerifiedAndConsumesCode()
    {
        var account = new StudentAccount("ana@student.uaic.ro", "hash");
        var context = new AuthHandlerTestContext(accounts: account);
        var challenge = context.AddChallenge(account, OtpPurpose.EmailVerification);

        var result = await CreateHandler(context).HandleAsync(new VerifyEmailCommand(challenge.Id, Code));

        result.IsSuccess.Should().BeTrue();
        account.EmailVerifiedAt.Should().Be(AuthHandlerTestContext.Now);
        challenge.IsConsumed.Should().BeTrue();
        context.UnitOfWork.SaveCount.Should().Be(1);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("12345")]
    [InlineData("1234567")]
    [InlineData("12a456")]
    public async Task Given_MalformedCode_When_VerifyingEmail_Then_ReturnsValidationWithoutSaving(string? code)
    {
        var account = new StudentAccount("ana@student.uaic.ro", "hash");
        var context = new AuthHandlerTestContext(accounts: account);
        var challenge = context.AddChallenge(account, OtpPurpose.EmailVerification);

        var result = await CreateHandler(context).HandleAsync(new VerifyEmailCommand(challenge.Id, code));

        result.Error.Type.Should().Be(ErrorType.Validation);
        result.Error.Code.Should().Be("Otp.InvalidInput");
        challenge.Attempts.Should().Be(0);
        context.UnitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task Given_MissingChallengeId_When_VerifyingEmail_Then_ReturnsValidation()
    {
        var context = new AuthHandlerTestContext();

        var result = await CreateHandler(context).HandleAsync(new VerifyEmailCommand(null, Code));

        result.Error.Code.Should().Be("Otp.InvalidInput");
    }

    [Fact]
    public async Task Given_EmptyChallengeId_When_VerifyingEmail_Then_ReturnsValidation()
    {
        var context = new AuthHandlerTestContext();

        var result = await CreateHandler(context).HandleAsync(new VerifyEmailCommand(Guid.Empty, Code));

        result.Error.Code.Should().Be("Otp.InvalidInput");
    }

    [Fact]
    public async Task Given_UnknownChallenge_When_VerifyingEmail_Then_ReturnsInvalidChallenge()
    {
        var context = new AuthHandlerTestContext();

        var result = await CreateHandler(context).HandleAsync(new VerifyEmailCommand(Guid.NewGuid(), Code));

        result.Error.Type.Should().Be(ErrorType.Unauthorized);
        result.Error.Code.Should().Be("Otp.InvalidChallenge");
        context.UnitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task Given_LoginChallenge_When_VerifyingEmail_Then_ReturnsInvalidChallengeAndKeepsAccountUnverified()
    {
        var account = new StudentAccount("ana@student.uaic.ro", "hash");
        var context = new AuthHandlerTestContext(accounts: account);
        var challenge = context.AddChallenge(account, OtpPurpose.Login);

        var result = await CreateHandler(context).HandleAsync(new VerifyEmailCommand(challenge.Id, Code));

        result.Error.Code.Should().Be("Otp.InvalidChallenge");
        account.IsEmailVerified.Should().BeFalse();
        challenge.IsConsumed.Should().BeFalse();
    }

    [Fact]
    public async Task Given_ChallengeOfDeletedAccount_When_VerifyingEmail_Then_ReturnsInvalidChallenge()
    {
        var context = new AuthHandlerTestContext();
        var challenge = context.AddChallenge(new StudentAccount("gone@student.uaic.ro", "hash"), OtpPurpose.EmailVerification);

        var result = await CreateHandler(context).HandleAsync(new VerifyEmailCommand(challenge.Id, Code));

        result.Error.Code.Should().Be("Otp.InvalidChallenge");
        challenge.IsConsumed.Should().BeFalse();
    }

    [Fact]
    public async Task Given_WrongCode_When_VerifyingEmail_Then_SavesAttemptAndKeepsAccountUnverified()
    {
        var account = new StudentAccount("ana@student.uaic.ro", "hash");
        var context = new AuthHandlerTestContext(accounts: account);
        var challenge = context.AddChallenge(account, OtpPurpose.EmailVerification);

        var result = await CreateHandler(context).HandleAsync(new VerifyEmailCommand(challenge.Id, "654321"));

        result.Error.Type.Should().Be(ErrorType.Unauthorized);
        result.Error.Code.Should().Be("Otp.InvalidCode");
        challenge.Attempts.Should().Be(1);
        account.IsEmailVerified.Should().BeFalse();
        context.UnitOfWork.SaveCount.Should().Be(1);
    }

    [Fact]
    public async Task Given_WrongCodeAndConcurrentSave_When_VerifyingEmail_Then_ReturnsSaveConflict()
    {
        var account = new StudentAccount("ana@student.uaic.ro", "hash");
        var context = new AuthHandlerTestContext(SaveConflict, account);
        var challenge = context.AddChallenge(account, OtpPurpose.EmailVerification);

        var result = await CreateHandler(context).HandleAsync(new VerifyEmailCommand(challenge.Id, "654321"));

        result.Error.Should().Be(SaveConflict);
        account.IsEmailVerified.Should().BeFalse();
    }

    [Fact]
    public async Task Given_CorrectCodeAndConcurrentSave_When_VerifyingEmail_Then_ReturnsSaveConflict()
    {
        var account = new StudentAccount("ana@student.uaic.ro", "hash");
        var context = new AuthHandlerTestContext(SaveConflict, account);
        var challenge = context.AddChallenge(account, OtpPurpose.EmailVerification);

        var result = await CreateHandler(context).HandleAsync(new VerifyEmailCommand(challenge.Id, Code));

        result.Error.Should().Be(SaveConflict);
        context.UnitOfWork.SaveCount.Should().Be(0);
    }

    private static readonly Error SaveConflict = Error.Conflict("Persistence.ConcurrencyConflict", "Conflict.");

    private static VerifyEmailHandler CreateHandler(AuthHandlerTestContext context) =>
        new(context.Verifier, context.UnitOfWork, context.Time);
}
