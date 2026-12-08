using System.Net;
using System.Net.Mail;
using System.Net.Mime;
using System.Text;
using CampusCanteen.Api.Domain.Auth;
using Microsoft.Extensions.Options;

namespace CampusCanteen.Api.Infrastructure.Email;

public sealed class SmtpEmailSender(IOptions<EmailOptions> options) : IEmailSender
{
    public async Task SendAsync(string to, string subject, string body, CancellationToken cancellationToken)
    {
        var settings = options.Value;
        using var client = new SmtpClient(settings.Host, settings.Port) { EnableSsl = settings.EnableSsl };
        if (!string.IsNullOrEmpty(settings.UserName))
            client.Credentials = new NetworkCredential(settings.UserName, settings.Password);

        using var message = new MailMessage(settings.From, to, subject, body)
        {
            SubjectEncoding = Encoding.UTF8,
            BodyEncoding = Encoding.UTF8
        };
        message.AlternateViews.Add(AlternateView.CreateAlternateViewFromString(
            EmailHtmlFormatter.Format(subject, body),
            Encoding.UTF8,
            MediaTypeNames.Text.Html));
        await client.SendMailAsync(message, cancellationToken);
    }
}
