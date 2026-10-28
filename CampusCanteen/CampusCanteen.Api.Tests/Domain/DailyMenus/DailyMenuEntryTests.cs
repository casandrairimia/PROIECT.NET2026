using CampusCanteen.Api.Domain;
using CampusCanteen.Api.Domain.DailyMenus;
using FluentAssertions;

namespace CampusCanteen.Api.Tests.Domain.DailyMenus;

public class DailyMenuEntryTests
{
    private static readonly Guid MenuItemId = Guid.Parse("c9b26a54-1d87-43f0-a6e2-5b8d0c7f2a02");

    [Fact]
    public void Given_ValidData_When_CreatingEntry_Then_SetsInitialValues()
    {
        var result = DailyMenuEntry.Create(MenuItemId, 20);

        result.IsSuccess.Should().BeTrue();
        result.Value.Id.Should().NotBe(Guid.Empty);
        result.Value.MenuItemId.Should().Be(MenuItemId);
        result.Value.InitialStock.Should().Be(20);
        result.Value.AvailableStock.Should().Be(20);
        result.Value.ReservedCount.Should().Be(0);
        result.Value.Version.Should().Be(0);
    }

    [Fact]
    public void Given_ZeroStock_When_CreatingEntry_Then_CreatesSoldOutEntry()
    {
        var result = DailyMenuEntry.Create(MenuItemId, 0);

        result.IsSuccess.Should().BeTrue();
        result.Value.AvailableStock.Should().Be(0);
    }

    [Fact]
    public void Given_EmptyMenuItemId_When_CreatingEntry_Then_ReturnsValidationError()
    {
        var result = DailyMenuEntry.Create(Guid.Empty, 20);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("DailyMenuEntry.EmptyMenuItemId");
        result.Error.Type.Should().Be(ErrorType.Validation);
    }

    [Fact]
    public void Given_NegativeStock_When_CreatingEntry_Then_ReturnsValidationError()
    {
        var result = DailyMenuEntry.Create(MenuItemId, -1);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("DailyMenuEntry.NegativeStock");
        result.Error.Type.Should().Be(ErrorType.Validation);
    }

    [Fact]
    public void Given_SufficientStock_When_Reserving_Then_DecreasesAvailableStockAndIncrementsVersion()
    {
        var entry = CreateEntry(20);

        var result = entry.Reserve(5);

        result.IsSuccess.Should().BeTrue();
        entry.AvailableStock.Should().Be(15);
        entry.InitialStock.Should().Be(20);
        entry.ReservedCount.Should().Be(5);
        entry.Version.Should().Be(1);
    }

    [Fact]
    public void Given_QuantityEqualToAvailableStock_When_Reserving_Then_LeavesNoAvailableStock()
    {
        var entry = CreateEntry(20);

        var result = entry.Reserve(20);

        result.IsSuccess.Should().BeTrue();
        entry.AvailableStock.Should().Be(0);
        entry.ReservedCount.Should().Be(20);
    }

    [Fact]
    public void Given_QuantityAboveAvailableStock_When_Reserving_Then_ReturnsConflictAndKeepsStock()
    {
        var entry = CreateEntry(20);

        var result = entry.Reserve(21);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("DailyMenuEntry.InsufficientStock");
        result.Error.Type.Should().Be(ErrorType.Conflict);
        entry.AvailableStock.Should().Be(20);
        entry.Version.Should().Be(0);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public void Given_NonPositiveQuantity_When_Reserving_Then_ReturnsValidationErrorAndKeepsStock(int quantity)
    {
        var entry = CreateEntry(20);

        var result = entry.Reserve(quantity);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("DailyMenuEntry.InvalidQuantity");
        result.Error.Type.Should().Be(ErrorType.Validation);
        entry.AvailableStock.Should().Be(20);
        entry.Version.Should().Be(0);
    }

    [Fact]
    public void Given_ReservedPortions_When_Releasing_Then_IncreasesAvailableStockAndIncrementsVersion()
    {
        var entry = CreateReservedEntry(stock: 20, reserved: 5);

        var result = entry.Release(3);

        result.IsSuccess.Should().BeTrue();
        entry.AvailableStock.Should().Be(18);
        entry.InitialStock.Should().Be(20);
        entry.ReservedCount.Should().Be(2);
        entry.Version.Should().Be(2);
    }

    [Fact]
    public void Given_ReservedPortions_When_ReleasingAllReserved_Then_RestoresInitialStock()
    {
        var entry = CreateReservedEntry(stock: 20, reserved: 5);

        var result = entry.Release(5);

        result.IsSuccess.Should().BeTrue();
        entry.AvailableStock.Should().Be(20);
        entry.ReservedCount.Should().Be(0);
    }

    [Fact]
    public void Given_QuantityAboveReservedPortions_When_Releasing_Then_ReturnsConflictAndKeepsStock()
    {
        var entry = CreateReservedEntry(stock: 20, reserved: 5);

        var result = entry.Release(6);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("DailyMenuEntry.ExcessRelease");
        result.Error.Type.Should().Be(ErrorType.Conflict);
        entry.AvailableStock.Should().Be(15);
        entry.Version.Should().Be(1);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-2)]
    public void Given_NonPositiveQuantity_When_Releasing_Then_ReturnsValidationErrorAndKeepsStock(int quantity)
    {
        var entry = CreateReservedEntry(stock: 20, reserved: 5);

        var result = entry.Release(quantity);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("DailyMenuEntry.InvalidQuantity");
        result.Error.Type.Should().Be(ErrorType.Validation);
        entry.AvailableStock.Should().Be(15);
        entry.Version.Should().Be(1);
    }

    [Fact]
    public void Given_ReservedPortions_When_IncreasingInitialStock_Then_PreservesReservedCount()
    {
        var entry = CreateReservedEntry(stock: 20, reserved: 5);

        var result = entry.ChangeInitialStock(30);

        result.IsSuccess.Should().BeTrue();
        entry.InitialStock.Should().Be(30);
        entry.AvailableStock.Should().Be(25);
        entry.ReservedCount.Should().Be(5);
        entry.Version.Should().Be(2);
    }

    [Fact]
    public void Given_ReservedPortions_When_ChangingInitialStockToReservedCount_Then_LeavesNoAvailableStock()
    {
        var entry = CreateReservedEntry(stock: 20, reserved: 5);

        var result = entry.ChangeInitialStock(5);

        result.IsSuccess.Should().BeTrue();
        entry.InitialStock.Should().Be(5);
        entry.AvailableStock.Should().Be(0);
        entry.ReservedCount.Should().Be(5);
    }

    [Fact]
    public void Given_SameInitialStock_When_ChangingInitialStock_Then_SucceedsWithoutIncrementingVersion()
    {
        var entry = CreateReservedEntry(stock: 20, reserved: 5);

        var result = entry.ChangeInitialStock(20);

        result.IsSuccess.Should().BeTrue();
        entry.InitialStock.Should().Be(20);
        entry.AvailableStock.Should().Be(15);
        entry.Version.Should().Be(1);
    }

    [Fact]
    public void Given_StockBelowReservedPortions_When_ChangingInitialStock_Then_ReturnsConflictAndKeepsStock()
    {
        var entry = CreateReservedEntry(stock: 20, reserved: 5);

        var result = entry.ChangeInitialStock(4);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("DailyMenuEntry.StockBelowReserved");
        result.Error.Type.Should().Be(ErrorType.Conflict);
        entry.InitialStock.Should().Be(20);
        entry.AvailableStock.Should().Be(15);
        entry.Version.Should().Be(1);
    }

    [Fact]
    public void Given_NegativeStock_When_ChangingInitialStock_Then_ReturnsValidationErrorAndKeepsStock()
    {
        var entry = CreateEntry(20);

        var result = entry.ChangeInitialStock(-1);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("DailyMenuEntry.NegativeStock");
        result.Error.Type.Should().Be(ErrorType.Validation);
        entry.InitialStock.Should().Be(20);
        entry.Version.Should().Be(0);
    }

    private static DailyMenuEntry CreateEntry(int stock) =>
        DailyMenuEntry.Create(MenuItemId, stock).Value;

    private static DailyMenuEntry CreateReservedEntry(int stock, int reserved)
    {
        var entry = CreateEntry(stock);
        entry.Reserve(reserved);
        return entry;
    }
}
