using CampusCanteen.Api.Domain.Common;

namespace CampusCanteen.Api.Tests.Domain;

public class ResultTests
{
    [Fact]
    public void Success_ExposesValueAndRejectsErrorAccess()
    {
        var result = Result<int>.Success(42);
        Assert.True(result.IsSuccess);
        Assert.False(result.IsFailure);
        Assert.Equal(42, result.Value);
        Assert.Throws<InvalidOperationException>(() => result.Error);
    }

    [Fact]
    public void Failure_ExposesErrorAndRejectsValueAccess()
    {
        var error = Error.Validation("Test.Invalid", "Invalid value.");
        var result = Result<int>.Failure(error);
        Assert.True(result.IsFailure);
        Assert.False(result.IsSuccess);
        Assert.Same(error, result.Error);
        Assert.Throws<InvalidOperationException>(() => result.Value);
    }
}