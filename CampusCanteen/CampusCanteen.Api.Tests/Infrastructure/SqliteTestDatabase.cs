using CampusCanteen.Api.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace CampusCanteen.Api.Tests.Infrastructure;

// One private in-memory SQLite database per test; it lives as long as the open connection.
internal sealed class SqliteTestDatabase : IDisposable
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");

    public SqliteTestDatabase()
    {
        _connection.Open();
        using var db = CreateContext();
        db.Database.EnsureCreated();
    }

    public CampusCanteenDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<CampusCanteenDbContext>().UseSqlite(_connection).Options);

    public void Dispose() => _connection.Dispose();
}
