using CampusCanteen.Api.Domain;
using CampusCanteen.Api.Domain.Orders;
using FluentAssertions;

namespace CampusCanteen.Api.Tests.Domain.Orders;

public class OrderIdempotencyKeyTests
{
    private static readonly Guid StudentId = Guid.Parse("0d8e6b3a-2f41-4c7e-9a15-6b3c2d1e0f9a");
    private static readonly Guid OrderId = Guid.Parse("7a2c4e6f-8b1d-4f3a-b5c7-9d0e1f2a3b4c");
    private static readonly DateTimeOffset CreatedAt = new(2026, 11, 2, 7, 0, 0, TimeSpan.Zero);
    private const string RequestHash = "ABCDEF0123456789";

    [Theory]
    [InlineData("k")]
    [InlineData("3f2b8c1e-7a4d-4e9b-9c1a-2d5e6f708192")]
    public void Given_ValidKey_When_Creating_Then_StoresAllValues(string key)
    {
        var result = OrderIdempotencyKey.Create(StudentId, key, RequestHash, OrderId, CreatedAt);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeEquivalentTo(new
        {
            StudentId, Key = key, RequestHash, OrderId, CreatedAt
        });
    }

    [Fact]
    public void Given_KeyWithMaximumLength_When_Creating_Then_Succeeds()
    {
        var key = new string('k', OrderIdempotencyKey.MaxLength);

        var result = OrderIdempotencyKey.Create(StudentId, key, RequestHash, OrderId, CreatedAt);

        result.IsSuccess.Should().BeTrue();
        result.Value.Key.Should().HaveLength(100);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("line\nbreak")]
    [InlineData("tab\tkey")]
    public void Given_EmptyOrControlCharacterKey_When_Creating_Then_ReturnsValidationError(string? key)
    {
        var result = OrderIdempotencyKey.Create(StudentId, key!, RequestHash, OrderId, CreatedAt);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Order.InvalidIdempotencyKey");
        result.Error.Type.Should().Be(ErrorType.Validation);
    }

    [Fact]
    public void Given_KeyLongerThanMaximum_When_Creating_Then_ReturnsValidationError()
    {
        var key = new string('k', OrderIdempotencyKey.MaxLength + 1);

        var result = OrderIdempotencyKey.Create(StudentId, key, RequestHash, OrderId, CreatedAt);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Order.InvalidIdempotencyKey");
        result.Error.Type.Should().Be(ErrorType.Validation);
    }
}
