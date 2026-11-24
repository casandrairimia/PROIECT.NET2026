using System.Net.Mail;
using CampusCanteen.Api.Domain.Auth;
using CampusCanteen.Api.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CampusCanteen.Api.Infrastructure.Auth;

public enum CanteenAdminSeedOutcome
{
    NotConfigured,
    AdminAlreadyExists,
    EmailTakenByOtherAccount,
    Created
}

// Creates the first canteen admin from configuration (Admin:Email, Admin:Password), so nobody has to
// promote an account by hand in the database. Only the password hash is stored; the password itself
// stays in configuration (for example the git-ignored .env as Admin__Email and Admin__Password).
public sealed class CanteenAdminSeeder(
    CampusCanteenDbContext db,
    IPasswordHasher<string> passwordHasher,
    TimeProvider timeProvider,
    ILogger<CanteenAdminSeeder> logger)
{
    public const string EmailKey = "Admin:Email";
    public const string PasswordKey = "Admin:Password";

    public async Task<CanteenAdminSeedOutcome> SeedAsync(
        string? email,
        string? password,
        CancellationToken cancellationToken = default)
    {
        email = email?.Trim();
        var hasEmail = !string.IsNullOrEmpty(email);
        var hasPassword = !string.IsNullOrEmpty(password);

        if (!hasEmail && !hasPassword)
            return CanteenAdminSeedOutcome.NotConfigured;

        if (!hasEmail || !hasPassword)
            throw new InvalidOperationException($"Configure both {EmailKey} and {PasswordKey}, or neither.");

        ValidateEmail(email!);
        ValidatePassword(password!);

        if (await db.StudentAccounts.AnyAsync(account => account.Role == UserRole.CanteenAdmin, cancellationToken))
            return CanteenAdminSeedOutcome.AdminAlreadyExists;

        var normalizedEmail = email!.ToUpperInvariant();
        if (await db.StudentAccounts.AnyAsync(account => account.NormalizedEmail == normalizedEmail, cancellationToken))
        {
            // An existing account is never promoted silently; changing its role is an explicit decision.
            logger.LogWarning(
                "No canteen admin was created: an account with the configured {EmailKey} already exists.",
                EmailKey);
            return CanteenAdminSeedOutcome.EmailTakenByOtherAccount;
        }

        var admin = new StudentAccount(
            email, passwordHasher.HashPassword(email, password!), UserRole.CanteenAdmin);
        // The address is chosen by whoever configures the server, so it needs no OTP confirmation.
        admin.MarkEmailVerified(timeProvider.GetUtcNow());
        db.StudentAccounts.Add(admin);
        await db.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Created the canteen admin account from {EmailKey}.", EmailKey);
        return CanteenAdminSeedOutcome.Created;
    }

    private static void ValidateEmail(string email)
    {
        if (email.Length > 254 || !MailAddress.TryCreate(email, out var address) || address.Address != email)
            throw new InvalidOperationException($"{EmailKey} must be a valid email address.");
    }

    // Same rules as registration, so the admin password is not weaker than a student's.
    private static void ValidatePassword(string password)
    {
        if (password.Length is < 12 or > 128 ||
            !password.Any(char.IsUpper) ||
            !password.Any(character => char.IsPunctuation(character) || char.IsSymbol(character)))
        {
            throw new InvalidOperationException(
                $"{PasswordKey} must have 12-128 characters, an uppercase letter and a special character.");
        }
    }
}

public static class CanteenAdminSeederExtensions
{
    public static IServiceCollection AddCanteenAdminSeeder(this IServiceCollection services) =>
        services.AddScoped<CanteenAdminSeeder>();

    // Runs after the schema migrations, before the first request.
    public static async Task SeedCanteenAdminAsync(
        this IServiceProvider services,
        IConfiguration configuration,
        CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        var seeder = scope.ServiceProvider.GetRequiredService<CanteenAdminSeeder>();
        await seeder.SeedAsync(
            configuration[CanteenAdminSeeder.EmailKey],
            configuration[CanteenAdminSeeder.PasswordKey],
            cancellationToken);
    }
}
