using CampusCanteen.Api.Common.KitchenOrders;
using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Domain.Orders;

namespace CampusCanteen.Api.Features.KitchenOrders.PickupCode;

public sealed class PickupCodeHandler(IOrderRepository orders, KitchenOrderMenuLookup menuLookup, TimeProvider timeProvider)
{
    public async Task<Result<PickupCodeSummary>> VerifyAsync(string? code, CancellationToken cancellationToken)
    {
        var validated = Validate(code);
        if (validated.IsFailure) return Result<PickupCodeSummary>.Failure(validated.Error);
        var loaded = await orders.GetByPickupCodeAsync(validated.Value, cancellationToken: cancellationToken);
        if (loaded.IsFailure) return Result<PickupCodeSummary>.Failure(loaded.Error);
        if (loaded.Value is null) return InvalidCode();
        if (timeProvider.GetUtcNow() < loaded.Value.PickupWindow.StartsAt) return NotStartedCode();
        if (timeProvider.GetUtcNow() >= loaded.Value.PickupWindow.EndsAt) return ExpiredCode();
        return await CreateSummaryAsync(loaded.Value, cancellationToken);
    }

    public async Task<Result<PickupCodeSummary>> ConfirmAsync(string? code, CancellationToken cancellationToken)
    {
        var validated = Validate(code);
        if (validated.IsFailure) return Result<PickupCodeSummary>.Failure(validated.Error);
        var loaded = await orders.GetByPickupCodeAsync(validated.Value, forUpdate: true, cancellationToken);
        if (loaded.IsFailure) return Result<PickupCodeSummary>.Failure(loaded.Error);
        var order = loaded.Value;
        if (order is null) return InvalidCode();
        if (timeProvider.GetUtcNow() < order.PickupWindow.StartsAt) return NotStartedCode();
        if (timeProvider.GetUtcNow() >= order.PickupWindow.EndsAt) return ExpiredCode();

        var summary = await CreateSummaryAsync(order, cancellationToken);
        if (summary.IsFailure) return summary;
        var marked = order.MarkPickedUp();
        if (marked.IsFailure) return Result<PickupCodeSummary>.Failure(marked.Error);
        var saved = await orders.SaveChangesAsync(cancellationToken);
        return saved.IsFailure ? Result<PickupCodeSummary>.Failure(saved.Error) :
            Result<PickupCodeSummary>.Success(summary.Value with { Status = OrderStatus.PickedUp.ToString() });
    }

    private async Task<Result<PickupCodeSummary>> CreateSummaryAsync(Order order, CancellationToken cancellationToken)
    {
        var lookup = await menuLookup.ResolveAsync([order], cancellationToken);
        if (lookup.IsFailure) return Result<PickupCodeSummary>.Failure(lookup.Error);
        var items = order.Lines.Select(line => new PickupCodeLine(
            lookup.Value[line.DailyMenuEntryId].Name, line.Quantity)).ToArray();
        return Result<PickupCodeSummary>.Success(new PickupCodeSummary(
            order.Id.ToString("N")[..8].ToUpperInvariant(), order.PickupWindow.StartsAt,
            order.PickupWindow.EndsAt, order.Status.ToString(), order.TotalPrice,
            Array.AsReadOnly(items)));
    }

    private static Result<string> Validate(string? code) =>
        code is { Length: 9 } && code.All(char.IsAsciiDigit)
            ? Result<string>.Success(code)
            : Result<string>.Failure(Error.Validation("Order.InvalidPickupCode", "Introdu un cod de ridicare valid, format din 9 cifre."));

    private static Result<PickupCodeSummary> InvalidCode() =>
        Result<PickupCodeSummary>.Failure(Error.NotFound("Order.PickupCodeNotFound", "Codul nu este valid sau comanda a fost deja ridicată."));

    private static Result<PickupCodeSummary> ExpiredCode() =>
        Result<PickupCodeSummary>.Failure(Error.Conflict("Order.PickupCodeExpired", "Intervalul de ridicare s-a încheiat. Codul nu mai poate fi folosit."));

    private static Result<PickupCodeSummary> NotStartedCode() =>
        Result<PickupCodeSummary>.Failure(Error.Conflict("Order.PickupCodeNotActive", "Codul devine activ la începutul intervalului de ridicare."));
}
