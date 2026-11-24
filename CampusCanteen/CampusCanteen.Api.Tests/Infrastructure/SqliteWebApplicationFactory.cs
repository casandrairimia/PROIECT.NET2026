using CampusCanteen.Api.Domain.Auth;
using CampusCanteen.Api.Infrastructure.Persistence;
using CampusCanteen.Api.Tests.Fakes;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;

namespace CampusCanteen.Api.Tests.Infrastructure;

// One private named in-memory SQLite database per factory. Each DbContext opens its own
// connection (safe for concurrent requests); the keep-alive connection keeps the DB alive.
internal sealed class SqliteWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly string _connectionString =
        $"Data Source=campuscanteen-tests-{Guid.NewGuid():N};Mode=Memory;Cache=Shared";
    private readonly SqliteConnection _keepAlive;
    private readonly List<IServiceScope> _scopes = [];
    private readonly TimeProvider? _timeProvider;

    public const string OtpCode = "123456";

    public RecordingEmailSender Emails { get; } = new();

    public SqliteWebApplicationFactory(TimeProvider? timeProvider = null)
    {
        _timeProvider = timeProvider;
        _keepAlive = new SqliteConnection(_connectionString);
        _keepAlive.Open();
    }

    // Resolves from a new scope, so verification reads use a fresh DbContext.
    public T CreateScopedService<T>() where T : notnull
    {
        var scope = Services.CreateScope();
        _scopes.Add(scope);
        return scope.ServiceProvider.GetRequiredService<T>();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting(
            $"ConnectionStrings:{PersistenceServiceCollectionExtensions.ConnectionStringName}",
            _connectionString);
        builder.ConfigureServices(services =>
        {
            // Emailed codes are random; tests need a known code and access to the sent emails.
            services.AddSingleton<IOtpGenerator>(new FixedOtpGenerator(OtpCode));
            services.AddSingleton<IEmailSender>(Emails);
            if (_timeProvider is not null)
                services.AddSingleton<TimeProvider>(_timeProvider);
        });
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            foreach (var scope in _scopes)
                scope.Dispose();
            _scopes.Clear();
        }

        base.Dispose(disposing);

        if (disposing)
            _keepAlive.Dispose();
    }
}
