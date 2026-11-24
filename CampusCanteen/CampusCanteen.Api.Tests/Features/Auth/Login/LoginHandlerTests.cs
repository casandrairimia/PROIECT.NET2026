using CampusCanteen.Api.Domain;
using CampusCanteen.Api.Domain.Auth;
using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Features.Auth.Login;
using FluentAssertions;

namespace CampusCanteen.Api.Tests.Features.Auth.Login;

public class LoginHandlerTests
{
    private const string Password = AuthHandlerTestContext.Password;

    [Fact]
    public async Task Given_VerifiedAccountAndCorrectPassword_When_LoggingIn_Then_EmailsLoginCodeWithoutToken()
    {
        var account = AuthHandlerTestContext.VerifiedAccount();
        var context = new AuthHandlerTestContext(accounts: account);

        var result = await CreateHandler(context).HandleAsync(new LoginCommand(" ANA@student.uaic.ro ", Password));

        result.IsSuccess.Should().BeTrue();
        var challenge = context.Challenges.Challenges.Should().ContainSingle().Which;
        result.Value.Should().Be(new LoginResponse(challenge.Id, AuthHandlerTestContext.Now.AddMinutes(5)));
        challenge.Purpose.Should().Be(OtpPurpose.Login);
        challenge.AccountId.Should().Be(account.Id);
        context.Email.Sent.Should().ContainSingle().Which.Body.Should().Contain(AuthHandlerTestContext.TestCode);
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

    [Fact]
    public async Task Given_ConcurrentSave_When_LoggingIn_Then_ReturnsConflictWithoutEmail()
    {
        var conflict = Error.Conflict("Persistence.ConcurrencyConflict", "Conflict.");
        var context = new AuthHandlerTestContext(conflict, AuthHandlerTestContext.VerifiedAccount());

        var result = await CreateHandler(context).HandleAsync(new LoginCommand("ana@student.uaic.ro", Password));

        result.Error.Should().Be(conflict);
        context.Email.Sent.Should().BeEmpty();
    }

    private static LoginHandler CreateHandler(AuthHandlerTestContext context) =>
        new(context.Accounts, context.Security, context.Issuer);
}
