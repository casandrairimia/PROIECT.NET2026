namespace CampusCanteen.Api.Infrastructure.Email;

public sealed class EmailOptions
{
    public const string SectionName = "Email";

    public string? Host { get; init; }
    public int Port { get; init; } = 587;
    public bool EnableSsl { get; init; } = true;
    public string? UserName { get; init; }
    public string? Password { get; init; }
    public string From { get; init; } = "no-reply@campuscanteen.local";
}
