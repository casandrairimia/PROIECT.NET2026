using CampusCanteen.Api.Domain.Auth;
using CampusCanteen.Api.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CampusCanteen.Api.Infrastructure.Auth;

public sealed record KitchenStaffAccountSettings(string? Email, string? Password);

// Creates kitchen staff accounts listed in configuration (Kitchen:Accounts:{i}:Email and :Password,
// in .env as Kitchen__Accounts__0__Email and Kitchen__Accounts__0__Password). Registration only creates
// students, so this is how kitchen staff get an account they can log in to with their real email.
// Only the password hash is stored.
public sealed class KitchenStaffSeeder(
    CampusCanteenDbContext db,
    IPasswordHasher<string> passwordHasher,
    TimeProvider timeProvider,
    ILogger<KitchenStaffSeeder> logger)
{
    public const string AccountsSection = "Kitchen:Accounts";

    // Returns how many accounts were created. Every entry is validated before anything is saved,
    // so one bad entry does not leave the list half applied.
    public async Task<int> SeedAsync(
        IReadOnlyList<KitchenStaffAccountSettings> accounts,
        CancellationToken cancellationToken = default)
    {
        var requested = Validate(accounts);
        if (requested.Count == 0)
            return 0;

        var normalizedEmails = requested.Select(account => account.Email.ToUpperInvariant()).ToList();
        var existing = await db.StudentAccounts.AsNoTracking()
            .Where(account => normalizedEmails.Contains(account.NormalizedEmail))
            .ToDictionaryAsync(account => account.NormalizedEmail, account => account.Role, cancellationToken);

        var now = timeProvider.GetUtcNow();
        var created = 0;
        for (var index = 0; index < requested.Count; index++)
        {
            var (email, password) = requested[index];
            if (existing.TryGetValue(email.ToUpperInvariant(), out var role))
            {
                // Existing accounts are left unchanged: no password reset and no silent role change.
                if (role != UserRole.KitchenStaff)
                {
                    logger.LogWarning(
                        "Kitchen staff account {Index} was not created: the email belongs to a {Role} account.",
                        index, role);
                }

                continue;
            }

            var account = new StudentAccount(email, passwordHasher.HashPassword(email, password), UserRole.KitchenStaff);
            // The address is chosen by whoever configures the server, so it needs no OTP confirmation.
            account.MarkEmailVerified(now);
            db.StudentAccounts.Add(account);
            created++;
        }

        if (created > 0)
        {
            await db.SaveChangesAsync(cancellationToken);
            logger.LogInformation("Created {Count} kitchen staff account(s) from {Section}.", created, AccountsSection);
        }

        return created;
    }

    private static List<(string Email, string Password)> Validate(IReadOnlyList<KitchenStaffAccountSettings> accounts)
    {
        var result = new List<(string Email, string Password)>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        for (var index = 0; index < accounts.Count; index++)
        {
            var emailKey = $"{AccountsSection}:{index}:Email";
            var passwordKey = $"{AccountsSection}:{index}:Password";
            var email = accounts[index].Email?.Trim();
            var password = accounts[index].Password;

            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
                throw new InvalidOperationException($"Configure both {emailKey} and {passwordKey}.");

            SeededAccountRules.ValidateEmail(email, emailKey);
            SeededAccountRules.ValidatePassword(password, passwordKey);

            if (!seen.Add(email))
                throw new InvalidOperationException($"{emailKey} is listed more than once in {AccountsSection}.");

            result.Add((email, password));
        }

        return result;
    }
}

public static class KitchenStaffSeederExtensions
{
    public static IServiceCollection AddKitchenStaffSeeder(this IServiceCollection services) =>
        services.AddScoped<KitchenStaffSeeder>();

    // Runs after the schema migrations, before the first request.
    public static async Task SeedKitchenStaffAsync(
        this IServiceProvider services,
        IConfiguration configuration,
        CancellationToken cancellationToken = default)
    {
        var accounts = configuration.GetSection(KitchenStaffSeeder.AccountsSection).GetChildren()
            .OrderBy(entry => int.TryParse(entry.Key, out var position) ? position : int.MaxValue)
            .Select(entry => new KitchenStaffAccountSettings(entry["Email"], entry["Password"]))
            .ToList();

        await using var scope = services.CreateAsyncScope();
        var seeder = scope.ServiceProvider.GetRequiredService<KitchenStaffSeeder>();
        await seeder.SeedAsync(accounts, cancellationToken);
    }
}
