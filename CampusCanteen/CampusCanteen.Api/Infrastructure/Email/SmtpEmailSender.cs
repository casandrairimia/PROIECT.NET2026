using System.Net;
using System.Net.Mail;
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

        using var message = new MailMessage(settings.From, to, subject, body);
        await client.SendMailAsync(message, cancellationToken);
    }
}
