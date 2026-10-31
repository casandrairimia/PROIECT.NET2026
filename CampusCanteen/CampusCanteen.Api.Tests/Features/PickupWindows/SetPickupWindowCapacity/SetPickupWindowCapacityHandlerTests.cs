using CampusCanteen.Api.Domain;
using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Domain.Orders;
using CampusCanteen.Api.Features.PickupWindows.SetPickupWindowCapacity;
using CampusCanteen.Api.Tests.Fakes;
using FluentAssertions;

namespace CampusCanteen.Api.Tests.Features.PickupWindows.SetPickupWindowCapacity;

public class SetPickupWindowCapacityHandlerTests
{
    private static readonly DateTimeOffset Start = new(2026, 11, 2, 12, 0, 0, TimeSpan.FromHours(2));
    private static readonly DateTimeOffset End = Start.AddMinutes(15);

    [Fact]
    public async Task Given_UnconfiguredWindow_When_Handling_Then_StoresWindowAndReturnsIt()
    {
        var repository = new FakePickupWindowRepository();
        var handler = new SetPickupWindowCapacityHandler(repository);

        var result = await handler.HandleAsync(new SetPickupWindowCapacityCommand(Start, End, 10));

        result.IsSuccess.Should().BeTrue();
        var stored = repository.Windows.Should().ContainSingle().Subject;
        result.Value.Should().Be(new SetPickupWindowCapacityResponse(stored.Id, Start, End, 10, 0, 10));
        stored.Capacity.Should().Be(10);
    }

    [Fact]
    public async Task Given_ConfiguredWindow_When_Handling_Then_ChangesCapacityOfSameWindow()
    {
        var existing = PickupWindow.Create(Start, End, 10).Value;
        var repository = new FakePickupWindowRepository(existing);
        var handler = new SetPickupWindowCapacityHandler(repository);

        var result = await handler.HandleAsync(new SetPickupWindowCapacityCommand(Start, End, 4));

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be(new SetPickupWindowCapacityResponse(existing.Id, Start, End, 4, 0, 4));
        repository.Windows.Should().ContainSingle().Which.Capacity.Should().Be(4);
    }

    [Fact]
    public async Task Given_ConfiguredWindowAndSameInstantInUtc_When_Handling_Then_ChangesCapacityOfSameWindow()
    {
        var existing = PickupWindow.Create(Start, End, 10).Value;
        var repository = new FakePickupWindowRepository(existing);
        var handler = new SetPickupWindowCapacityHandler(repository);

        var result = await handler.HandleAsync(
            new SetPickupWindowCapacityCommand(Start.ToUniversalTime(), End.ToUniversalTime(), 6));

        result.IsSuccess.Should().BeTrue();
        result.Value.Id.Should().Be(existing.Id);
        repository.Windows.Should().ContainSingle().Which.Capacity.Should().Be(6);
    }

    [Fact]
    public async Task Given_ConfiguredWindowWithBookings_When_Handling_Then_ReturnsAvailableSeatsAfterBookings()
    {
        var existing = PickupWindow.Create(Start, End, 10).Value;
        existing.Reserve();
        existing.Reserve();
        var repository = new FakePickupWindowRepository(existing);
        var handler = new SetPickupWindowCapacityHandler(repository);

        var result = await handler.HandleAsync(new SetPickupWindowCapacityCommand(Start, End, 5));

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be(new SetPickupWindowCapacityResponse(existing.Id, Start, End, 5, 2, 3));
    }

    [Theory]
    [InlineData(20, 0, 10, "PickupWindow.InvalidDuration")]
    [InlineData(15, 7, 10, "PickupWindow.InvalidStart")]
    [InlineData(15, 0, 0, "PickupWindow.InvalidCapacity")]
    public async Task Given_InvalidCommand_When_Handling_Then_ReturnsValidationErrorAndStoresNothing(
        int durationMinutes, int startOffsetMinutes, int capacity, string expectedCode)
    {
        var repository = new FakePickupWindowRepository();
        var handler = new SetPickupWindowCapacityHandler(repository);
        var start = Start.AddMinutes(startOffsetMinutes);

        var result = await handler.HandleAsync(
            new SetPickupWindowCapacityCommand(start, start.AddMinutes(durationMinutes), capacity));

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be(expectedCode);
        result.Error.Type.Should().Be(ErrorType.Validation);
        repository.Windows.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_ConfiguredWindowAndInvalidCapacity_When_Handling_Then_ReturnsValidationErrorAndKeepsCapacity()
    {
        var existing = PickupWindow.Create(Start, End, 10).Value;
        var repository = new FakePickupWindowRepository(existing);
        var handler = new SetPickupWindowCapacityHandler(repository);

        var result = await handler.HandleAsync(new SetPickupWindowCapacityCommand(Start, End, 0));

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("PickupWindow.InvalidCapacity");
        result.Error.Type.Should().Be(ErrorType.Validation);
        existing.Capacity.Should().Be(10);
        existing.Version.Should().Be(0);
    }

    [Fact]
    public async Task Given_CapacityBelowBookedCount_When_Handling_Then_ReturnsConflictAndKeepsCapacity()
    {
        var existing = PickupWindow.Create(Start, End, 10).Value;
        existing.Reserve();
        existing.Reserve();
        var repository = new FakePickupWindowRepository(existing);
        var handler = new SetPickupWindowCapacityHandler(repository);

        var result = await handler.HandleAsync(new SetPickupWindowCapacityCommand(Start, End, 1));

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("PickupWindow.CapacityBelowBooked");
        result.Error.Type.Should().Be(ErrorType.Conflict);
        existing.Capacity.Should().Be(10);
        existing.BookedCount.Should().Be(2);
    }

    [Fact]
    public async Task Given_RepositoryRejectsAdd_When_Handling_Then_ReturnsRepositoryErrorAndStoresNothing()
    {
        var failure = Error.Conflict("PickupWindow.DuplicateStart", "A pickup window with this start already exists.");
        var repository = new FakePickupWindowRepository { AddFailure = failure };
        var handler = new SetPickupWindowCapacityHandler(repository);

        var result = await handler.HandleAsync(new SetPickupWindowCapacityCommand(Start, End, 10));

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(failure);
        repository.Windows.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_RepositoryRejectsUpdate_When_Handling_Then_ReturnsRepositoryError()
    {
        var existing = PickupWindow.Create(Start, End, 10).Value;
        var failure = Error.Conflict("PickupWindow.ConcurrencyConflict", "The pickup window was changed by another operation.");
        var repository = new FakePickupWindowRepository(existing) { UpdateFailure = failure };
        var handler = new SetPickupWindowCapacityHandler(repository);

        var result = await handler.HandleAsync(new SetPickupWindowCapacityCommand(Start, End, 4));

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(failure);
        repository.Windows.Should().ContainSingle();
    }

    [Fact]
    public async Task Given_CancelledToken_When_Handling_Then_ThrowsAndStoresNothing()
    {
        var repository = new FakePickupWindowRepository();
        var handler = new SetPickupWindowCapacityHandler(repository);

        var act = () => handler.HandleAsync(new SetPickupWindowCapacityCommand(Start, End, 10), new CancellationToken(true));

        await act.Should().ThrowAsync<OperationCanceledException>();
        repository.Windows.Should().BeEmpty();
    }
}
