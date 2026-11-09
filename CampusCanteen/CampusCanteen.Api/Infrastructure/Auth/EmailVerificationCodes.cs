using System.Globalization;
using System.Net;
using System.Net.Mail;
using System.Security.Cryptography;
using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Domain.Auth;
using Microsoft.AspNetCore.Identity;

namespace CampusCanteen.Api.Infrastructure.Auth;

public sealed class EmailVerificationCodes(
    IPasswordHasher<string> hasher,
    TimeProvider timeProvider,
    IConfiguration configuration,
    IHostEnvironment environment,
    ILogger<EmailVerificationCodes> logger) : IEmailVerificationCodes
{
    public bool CanDeliver => environment.IsDevelopment() ||
        (!string.IsNullOrWhiteSpace(configuration["Smtp:Host"]) &&
         !string.IsNullOrWhiteSpace(configuration["Smtp:From"]));

    public string Create(StudentAccount account)
    {
        var code = RandomNumberGenerator.GetInt32(1_000_000)
            .ToString("D6", CultureInfo.InvariantCulture);
        account.SetEmailVerificationCode(
            hasher.HashPassword(account.Email, code), timeProvider.GetUtcNow().AddMinutes(10));
        return code;
    }

    public bool Matches(StudentAccount account, string code) =>
        account.EmailVerificationHash is { } hash &&
        hasher.VerifyHashedPassword(account.Email, hash, code) != PasswordVerificationResult.Failed;

    public async Task<bool> SendAsync(string email, string code, CancellationToken cancellationToken)
    {
        var host = configuration["Smtp:Host"];
        var from = configuration["Smtp:From"];

        if (string.IsNullOrWhiteSpace(host) || string.IsNullOrWhiteSpace(from))
        {
            if (!environment.IsDevelopment())
                return false;

            logger.LogInformation("Development email verification for {Email}: {Code}", email, code);
            return true;
        }

        using var message = new MailMessage(from, email, "CampusCanteen - confirmare email",
            $"Codul de verificare este {code}. Expiră în 10 minute.");
        using var client = new SmtpClient(host, configuration.GetValue("Smtp:Port", 587))
        {
            EnableSsl = true
        };

        var username = configuration["Smtp:Username"];
        if (!string.IsNullOrWhiteSpace(username))
            client.Credentials = new NetworkCredential(username, configuration["Smtp:Password"]);

        try
        {
            await client.SendMailAsync(message, cancellationToken);
            return true;
        }
        catch (SmtpException exception)
        {
            logger.LogWarning(exception, "Email verification delivery failed");
            return false;
        }
    }
}
