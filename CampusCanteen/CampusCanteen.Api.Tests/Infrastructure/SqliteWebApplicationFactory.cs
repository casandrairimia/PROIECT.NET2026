using CampusCanteen.Api.Infrastructure.Persistence;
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

    public SqliteWebApplicationFactory()
    {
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

    protected override void ConfigureWebHost(IWebHostBuilder builder) =>
        builder.UseSetting(
            $"ConnectionStrings:{PersistenceServiceCollectionExtensions.ConnectionStringName}",
            _connectionString);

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
