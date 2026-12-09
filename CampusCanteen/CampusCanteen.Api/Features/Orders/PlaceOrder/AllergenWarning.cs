using System.Security.Cryptography;
using System.Text.Json;

namespace CampusCanteen.Api.Features.Orders.PlaceOrder;

public sealed record AllergenWarning(IReadOnlyDictionary<string, string[]> Matches, string Confirmation)
{
    internal const string Code = "Order.AllergenWarning";

    internal static string GetConfirmation(PlaceOrderCommand command, IReadOnlyDictionary<string, string[]> matches)
    {
        var payload = JsonSerializer.SerializeToUtf8Bytes(new
        {
            Order = command with { AllergenConfirmation = null,  IdempotencyKey = null },
            Matches = matches
        });

        return Convert.ToHexString(SHA256.HashData(payload));
    }
}
