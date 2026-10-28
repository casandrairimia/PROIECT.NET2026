using CampusCanteen.Api.Domain;
using CampusCanteen.Api.Domain.Orders;
using FluentAssertions;

namespace CampusCanteen.Api.Tests.Domain.Orders;

public class OrderLineTests
{
    private static readonly Guid EntryId = Guid.Parse("c9b26a54-1d87-43f0-a6e2-5b8d0c7f2a02");

    public static TheoryData<decimal> NonPositivePrices => new() { 0m, -0.01m, -10m };

    [Fact]
    public void Given_ValidData_When_CreatingOrderLine_Then_SnapshotsPriceAndComputesSubtotal()
    {
        var result = OrderLine.Create(EntryId, 3, 12.50m);

        result.IsSuccess.Should().BeTrue();
        result.Value.Id.Should().NotBe(Guid.Empty);
        result.Value.DailyMenuEntryId.Should().Be(EntryId);
        result.Value.Quantity.Should().Be(3);
        result.Value.UnitPrice.Should().Be(12.50m);
        result.Value.Subtotal.Should().Be(37.50m);
    }

    [Fact]
    public void Given_EmptyEntryId_When_CreatingOrderLine_Then_ReturnsValidationError()
    {
        var result = OrderLine.Create(Guid.Empty, 1, 10m);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("OrderLine.EmptyEntryId");
        result.Error.Type.Should().Be(ErrorType.Validation);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Given_NonPositiveQuantity_When_CreatingOrderLine_Then_ReturnsValidationError(int quantity)
    {
        var result = OrderLine.Create(EntryId, quantity, 10m);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("OrderLine.InvalidQuantity");
        result.Error.Type.Should().Be(ErrorType.Validation);
    }

    [Theory]
    [MemberData(nameof(NonPositivePrices))]
    public void Given_NonPositiveUnitPrice_When_CreatingOrderLine_Then_ReturnsValidationError(decimal price)
    {
        var result = OrderLine.Create(EntryId, 1, price);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("OrderLine.InvalidPrice");
        result.Error.Type.Should().Be(ErrorType.Validation);
    }

    [Fact]
    public void Given_MaximumPriceAndSinglePortion_When_CreatingOrderLine_Then_SubtotalIsMaximumDecimal()
    {
        var result = OrderLine.Create(EntryId, 1, decimal.MaxValue);

        result.IsSuccess.Should().BeTrue();
        result.Value.Subtotal.Should().Be(decimal.MaxValue);
    }

    [Fact]
    public void Given_MaximumPriceAndTwoPortions_When_CreatingOrderLine_Then_ReturnsTotalTooLarge()
    {
        var result = OrderLine.Create(EntryId, 2, decimal.MaxValue);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("OrderLine.TotalTooLarge");
        result.Error.Type.Should().Be(ErrorType.Validation);
    }

    [Fact]
    public void Given_ScaledPriceWhoseProductEqualsMaximum_When_CreatingOrderLine_Then_AcceptsLine()
    {
        var result = OrderLine.Create(EntryId, 10, 7922816251426433759354395033.5m);

        result.IsSuccess.Should().BeTrue();
        result.Value.Subtotal.Should().Be(decimal.MaxValue);
    }

    [Fact]
    public void Given_ScaledPriceWhoseProductExceedsMaximum_When_CreatingOrderLine_Then_ReturnsTotalTooLarge()
    {
        var result = OrderLine.Create(EntryId, 11, 7922816251426433759354395033.5m);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("OrderLine.TotalTooLarge");
    }
}
