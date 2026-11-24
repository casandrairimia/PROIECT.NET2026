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
            services.Configure<EmailOptions>(section);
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
