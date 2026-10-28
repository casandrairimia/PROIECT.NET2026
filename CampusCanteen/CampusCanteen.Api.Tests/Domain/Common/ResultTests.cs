using CampusCanteen.Api.Domain.Common;
using FluentAssertions;

namespace CampusCanteen.Api.Tests.Domain.Common;

public class ResultTests
{
    [Fact]
    public void Given_Value_When_CreatingSuccess_Then_ExposesValue()
    {
        var result = Result<int>.Success(42);

        result.IsSuccess.Should().BeTrue();
        result.IsFailure.Should().BeFalse();
        result.Value.Should().Be(42);
    }

    [Fact]
    public void Given_SuccessfulResult_When_AccessingError_Then_ThrowsInvalidOperationException()
    {
        var result = Result<int>.Success(42);

        var act = () => result.Error;

        act.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void Given_Error_When_CreatingFailure_Then_ExposesError()
    {
        var error = Error.Validation("Test.Invalid", "Invalid value.");

        var result = Result<int>.Failure(error);

        result.IsFailure.Should().BeTrue();
        result.IsSuccess.Should().BeFalse();
        result.Error.Should().BeSameAs(error);
    }

    [Fact]
    public void Given_FailedResult_When_AccessingValue_Then_ThrowsInvalidOperationException()
    {
        var result = Result<int>.Failure(Error.Validation("Test.Invalid", "Invalid value."));

        var act = () => result.Value;

        act.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void Given_Value_When_ConvertingImplicitly_Then_ReturnsSuccess()
    {
        Result<string> result = "converted";

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be("converted");
    }
}
