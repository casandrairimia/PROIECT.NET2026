using CampusCanteen.Api.Domain;
using CampusCanteen.Api.Domain.Auth;
using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Features.Auth.Register;
using FluentAssertions;
using Microsoft.AspNetCore.Identity;

namespace CampusCanteen.Api.Tests.Features.Auth.Register;

public class RegisterHandlerTests
{
    private const string Password = "Valid-password-1!";

    [Fact]
    public async Task Given_ValidStudentEmail_When_Registering_Then_CreatesUnverifiedStudentAndEmailsCode()
    {
        var context = new AuthHandlerTestContext();

        var result = await CreateHandler(context).HandleAsync(new RegisterCommand("ana@student.uaic.ro", Password));

        result.IsSuccess.Should().BeTrue();
        var account = context.Accounts.Accounts.Should().ContainSingle().Which;
        account.Role.Should().Be(UserRole.Student);
        account.IsEmailVerified.Should().BeFalse();
        var challenge = context.Challenges.Challenges.Should().ContainSingle().Which;
        challenge.Purpose.Should().Be(OtpPurpose.EmailVerification);
        result.Value.Should().Be(new RegisterResponse(
            account.Id, false, challenge.Id, AuthHandlerTestContext.Now.AddMinutes(15)));
        var email = context.Email.Sent.Should().ContainSingle().Which;
        email.To.Should().Be("ana@student.uaic.ro");
        email.Body.Should().Contain(AuthHandlerTestContext.TestCode);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("not-an-email")]
    [InlineData("Ana <ana@student.uaic.ro>")]
    public async Task Given_InvalidEmail_When_Registering_Then_ReturnsInvalidEmail(string? email)
    {
        var context = new AuthHandlerTestContext();

        var result = await CreateHandler(context).HandleAsync(new RegisterCommand(email, Password));

        result.Error.Type.Should().Be(ErrorType.Validation);
        result.Error.Code.Should().Be("Auth.InvalidEmail");
        context.Accounts.Accounts.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_TooLongEmail_When_Registering_Then_ReturnsInvalidEmail()
    {
        var context = new AuthHandlerTestContext();
        var email = new string('a', 240) + "@student.uaic.ro";

        var result = await CreateHandler(context).HandleAsync(new RegisterCommand(email, Password));

        result.Error.Code.Should().Be("Auth.InvalidEmail");
    }

    [Fact]
    public async Task Given_NonStudentDomain_When_Registering_Then_ReturnsInvalidEmailDomain()
    {
        var context = new AuthHandlerTestContext();

        var result = await CreateHandler(context).HandleAsync(new RegisterCommand("ana@uaic.ro", Password));

        result.Error.Code.Should().Be("Auth.InvalidEmailDomain");
        context.Email.Sent.Should().BeEmpty();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("Short-1!")]
    public async Task Given_PasswordOutsideLengthLimits_When_Registering_Then_ReturnsInvalidPassword(string? password)
    {
        var context = new AuthHandlerTestContext();

        var result = await CreateHandler(context).HandleAsync(new RegisterCommand("ana@student.uaic.ro", password));

        result.Error.Code.Should().Be("Auth.InvalidPassword");
        context.Accounts.Accounts.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_TooLongPassword_When_Registering_Then_ReturnsInvalidPassword()
    {
        var context = new AuthHandlerTestContext();

        var result = await CreateHandler(context).HandleAsync(
            new RegisterCommand("ana@student.uaic.ro", "A!" + new string('a', 127)));

        result.Error.Code.Should().Be("Auth.InvalidPassword");
    }

    [Theory]
    [InlineData("no-uppercase-123!")]
    [InlineData("NoSpecialCharacter1")]
    public async Task Given_WeakPassword_When_Registering_Then_ReturnsInvalidPassword(string password)
    {
        var context = new AuthHandlerTestContext();

        var result = await CreateHandler(context).HandleAsync(new RegisterCommand("ana@student.uaic.ro", password));

        result.Error.Code.Should().Be("Auth.InvalidPassword");
        context.Accounts.Accounts.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_ExistingEmail_When_Registering_Then_ReturnsConflictWithoutCode()
    {
        var conflict = Error.Conflict("Auth.EmailAlreadyExists", "Există deja un cont cu acest email.");
        var context = new AuthHandlerTestContext();
        var handler = new RegisterHandler(
            new Fakes.FakeStudentAccountRepository { AddFailure = conflict },
            new PasswordHasher<string>(),
            context.Issuer);

        var result = await handler.HandleAsync(new RegisterCommand("ana@student.uaic.ro", Password));

        result.Error.Should().Be(conflict);
        context.Challenges.Challenges.Should().BeEmpty();
        context.Email.Sent.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_ConcurrentSaveOfCode_When_Registering_Then_ReturnsConflictWithoutEmail()
    {
        var conflict = Error.Conflict("Persistence.ConcurrencyConflict", "Conflict.");
        var context = new AuthHandlerTestContext(conflict);

        var result = await CreateHandler(context).HandleAsync(new RegisterCommand("ana@student.uaic.ro", Password));

        result.Error.Should().Be(conflict);
        context.Email.Sent.Should().BeEmpty();
    }

    private static RegisterHandler CreateHandler(AuthHandlerTestContext context) =>
        new(context.Accounts, new PasswordHasher<string>(), context.Issuer);
}
