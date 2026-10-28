using CampusCanteen.Api.Domain;
using CampusCanteen.Api.Domain.Common;
using FluentAssertions;

namespace CampusCanteen.Api.Tests.Domain.Common;

public class ErrorTests
{
    [Fact]
    public void Given_CodeAndMessage_When_CreatingValidationError_Then_HasValidationTypeWithoutFieldErrors()
    {
        var error = Error.Validation("Test.Invalid", "Invalid value.");

        error.Code.Should().Be("Test.Invalid");
        error.Message.Should().Be("Invalid value.");
        error.Type.Should().Be(ErrorType.Validation);
        error.FieldErrors.Should().BeNull();
    }

    [Fact]
    public void Given_CodeAndMessage_When_CreatingNotFoundError_Then_HasNotFoundType()
    {
        var error = Error.NotFound("Test.Missing", "Missing value.");

        error.Code.Should().Be("Test.Missing");
        error.Message.Should().Be("Missing value.");
        error.Type.Should().Be(ErrorType.NotFound);
        error.FieldErrors.Should().BeNull();
    }

    [Fact]
    public void Given_CodeAndMessage_When_CreatingConflictError_Then_HasConflictType()
    {
        var error = Error.Conflict("Test.Conflict", "Conflicting value.");

        error.Code.Should().Be("Test.Conflict");
        error.Message.Should().Be("Conflicting value.");
        error.Type.Should().Be(ErrorType.Conflict);
        error.FieldErrors.Should().BeNull();
    }

    [Fact]
    public void Given_FieldErrors_When_CreatingValidationErrorWithFields_Then_ExposesFieldErrors()
    {
        var fieldErrors = new Dictionary<string, string[]> { ["name"] = ["Name is required."] };

        var error = Error.ValidationWithFields("Test.Fields", "Invalid fields.", fieldErrors);

        error.Code.Should().Be("Test.Fields");
        error.Message.Should().Be("Invalid fields.");
        error.Type.Should().Be(ErrorType.Validation);
        error.FieldErrors.Should().BeSameAs(fieldErrors);
    }
}
