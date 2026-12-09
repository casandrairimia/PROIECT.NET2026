using CampusCanteen.Api.Domain;
using CampusCanteen.Api.Domain.Auth;
using FluentAssertions;

namespace CampusCanteen.Api.Tests.Domain.Auth;

public class PasswordPolicyTests
{
    private const string LengthMessage = "Parola trebuie să aibă între 12 și 128 de caractere.";
    private const string CharactersMessage =
        "Parola trebuie să conțină cel puțin o majusculă și un caracter special (de exemplu, !, @ sau #).";

    [Theory]
    [InlineData("Parola-buna1")]
    [InlineData("Parola#lunga-de-tot")]
    public void Given_StrongPassword_When_Validating_Then_Succeeds(string password)
    {
        var result = PasswordPolicy.Validate(password);

        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public void Given_PasswordWithMaximumLength_When_Validating_Then_Succeeds()
    {
        var password = "A!" + new string('a', PasswordPolicy.MaxLength - 2);

        var result = PasswordPolicy.Validate(password);

        result.IsSuccess.Should().BeTrue();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("Scurta-1!")]
    [InlineData("Unsprezece!")]
    public void Given_MissingOrShortPassword_When_Validating_Then_ReturnsLengthError(string? password)
    {
        var result = PasswordPolicy.Validate(password);

        result.IsFailure.Should().BeTrue();
        result.Error.Type.Should().Be(ErrorType.Validation);
        result.Error.Code.Should().Be("Auth.InvalidPassword");
        result.Error.Message.Should().Be(LengthMessage);
    }

    [Fact]
    public void Given_TooLongPassword_When_Validating_Then_ReturnsLengthError()
    {
        var password = "A!" + new string('a', PasswordPolicy.MaxLength - 1);

        var result = PasswordPolicy.Validate(password);

        result.Error.Message.Should().Be(LengthMessage);
    }

    [Theory]
    [InlineData("fara-majuscula1")]
    [InlineData("FaraCaracterSpecial1")]
    public void Given_PasswordWithoutUppercaseOrSymbol_When_Validating_Then_ReturnsCharactersError(string password)
    {
        var result = PasswordPolicy.Validate(password);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Auth.InvalidPassword");
        result.Error.Message.Should().Be(CharactersMessage);
    }
}
