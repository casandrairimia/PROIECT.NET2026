using System.Data.Common;
using CampusCanteen.Api.Domain.Common;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace CampusCanteen.Api.Infrastructure.Persistence;

public sealed class SqliteTextNormalizationInterceptor : DbConnectionInterceptor
{
    public override void ConnectionOpened(DbConnection connection, ConnectionEndEventData eventData)
    {
        if (connection is SqliteConnection sqliteConnection)
            RegisterNormalizationFunction(sqliteConnection);
    }

    public override Task ConnectionOpenedAsync(
        DbConnection connection,
        ConnectionEndEventData eventData,
        CancellationToken cancellationToken = default)
    {
        if (connection is SqliteConnection sqliteConnection)
            RegisterNormalizationFunction(sqliteConnection);

        return Task.CompletedTask;
    }

    private static void RegisterNormalizationFunction(SqliteConnection connection) =>
        connection.CreateFunction(
            "normalize_text",
            (string? value) => SearchText.Normalize(value),
            isDeterministic: true);
}
