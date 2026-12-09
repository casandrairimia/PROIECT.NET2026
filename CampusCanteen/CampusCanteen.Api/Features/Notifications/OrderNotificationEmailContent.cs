using System.Globalization;
using CampusCanteen.Api.Domain.Notifications;
using CampusCanteen.Api.Domain.Orders;

namespace CampusCanteen.Api.Features.Notifications;

internal static class OrderNotificationEmailContent
{
    private static readonly CultureInfo RomanianCulture = CultureInfo.GetCultureInfo("ro-RO");

    public static (string Subject, string Body) Create(OrderNotification notification, Order order)
    {
        var reference = notification.OrderId.ToString("N")[..8].ToUpperInvariant();
        var date = order.MenuDate.ToString("dddd, d MMMM yyyy", RomanianCulture);
        var pickup = $"{order.PickupWindow.StartsAt:HH:mm}–{order.PickupWindow.EndsAt:HH:mm}";
        var portions = order.Lines.Sum(line => line.Quantity);
        var total = $"{order.TotalPrice.ToString("N2", RomanianCulture)} lei";
        var (subjectStatus, details) = notification.Status switch
        {
            OrderStatus.Placed => ("a fost înregistrată",
                "Am înregistrat comanda și am rezervat porțiile în stoc. Îți vom trimite un alt mesaj când va fi gata de ridicare."),
            OrderStatus.Ready => ("este gata de ridicare",
                "Comanda este pregătită. Te așteptăm la cantină în intervalul ales pentru ridicare."),
            OrderStatus.Cancelled => ("a fost anulată",
                "Comanda nu mai este activă, iar porțiile rezervate au fost eliberate. Verifică aplicația dacă nu te așteptai la această schimbare."),
            OrderStatus.PickedUp => ("a fost ridicată",
                "Ridicarea comenzii a fost înregistrată. Îți mulțumim și poftă bună!"),
            OrderStatus.NoShow => ("a fost marcată ca neridicată",
                "Intervalul de ridicare s-a încheiat, iar comanda a fost marcată ca neridicată. Dacă informația nu este corectă, te rugăm să discuți cu personalul cantinei."),
            _ => throw new ArgumentOutOfRangeException(nameof(notification.Status))
        };

        var subject = $"Comanda {reference} {subjectStatus} - CampusCanteen";
        var body = $"""
            Bună!

            {notification.Message} {details}

            Detalii comandă
            Referință: {reference}
            Data ridicării: {date}
            Interval de ridicare: {pickup}
            Porții: {portions}
            Total: {total}

            Poți consulta comenzile și notificările tale în CampusCanteen.

            Poftă bună,
            Echipa CampusCanteen
            """;

        return (subject, body);
    }
}
