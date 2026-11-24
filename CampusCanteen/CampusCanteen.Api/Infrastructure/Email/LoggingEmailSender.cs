using CampusCanteen.Api.Domain.Auth;

namespace CampusCanteen.Api.Infrastructure.Email;

// Development only: the email, including the code, is written to the application log.
public sealed class LoggingEmailSender(ILogger<LoggingEmailSender> logger) : IEmailSender
{
    public Task SendAsync(string to, string subject, string body, CancellationToken cancellationToken)
    {
        logger.LogInformation("Email to {To}: {Subject}. {Body}", to, subject, body);
        return Task.CompletedTask;
    }
}
