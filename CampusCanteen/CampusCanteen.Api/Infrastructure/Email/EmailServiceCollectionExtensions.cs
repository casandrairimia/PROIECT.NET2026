using CampusCanteen.Api.Domain.Auth;

namespace CampusCanteen.Api.Infrastructure.Email;

public static class EmailServiceCollectionExtensions
{
    public static IServiceCollection AddEmailSender(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        var section = configuration.GetSection(EmailOptions.SectionName);
        if (!string.IsNullOrWhiteSpace(section[nameof(EmailOptions.Host)]))
        {
            services.AddOptions<EmailOptions>()
                .Bind(section)
                .Validate(options => !string.IsNullOrWhiteSpace(options.Host), "Email:Host is required.")
                .Validate(options => options.Port is > 0 and <= 65535, "Email:Port must be between 1 and 65535.")
                .Validate(options => System.Net.Mail.MailAddress.TryCreate(options.From, out _), "Email:From must be a valid email address.")
                .Validate(options => string.IsNullOrWhiteSpace(options.UserName) || !string.IsNullOrWhiteSpace(options.Password), "Email:Password is required when Email:UserName is configured.")
                .ValidateOnStart();
            services.AddScoped<IEmailSender, SmtpEmailSender>();
        }
        else if (environment.IsDevelopment())
        {
            services.AddScoped<IEmailSender, LoggingEmailSender>();
        }
        else
        {
            throw new InvalidOperationException("Configure Email:Host before starting outside Development.");
        }

        return services;
    }
}
