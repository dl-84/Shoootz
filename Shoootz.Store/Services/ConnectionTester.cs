using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Result;
using Result.Types;
using Shoootz.Store.Extensions;
using Shoootz.Store.Types;

namespace Shoootz.Store.Services;

public class ConnectionTester : IConnectionTester
{
    public Task<Result<Unit, DbConnectionError>> Run(ProviderType provider, string connectionString)
    {
        return provider switch
        {
            ProviderType.PostgreSql => PostgreSql(connectionString),
            _ => Task.FromResult(Sqlite(connectionString)),
        };
    }

    private static async Task<Result<Unit, DbConnectionError>> PostgreSql(string connectionString)
    {
        try
        {
            DbContextOptionsBuilder<AppDbContext> builder = new DbContextOptionsBuilder<AppDbContext>();
            builder.UseProvider(ProviderType.PostgreSql, connectionString);

            await using (AppDbContext context = new AppDbContext(builder.Options))
            {
                bool canConnect = await context.Database.CanConnectAsync().ConfigureAwait(false);

                if (!canConnect)
                {
                    return new Error<DbConnectionError>(new DbConnectionError("Connection failed."));
                }

                return Unit.Value;
            }
        }
        catch (Exception exception)
        {
            return new Error<DbConnectionError>(new DbConnectionError(exception.Message));
        }
    }

    private static Result<Unit, DbConnectionError> Sqlite(string connectionString)
    {
        try
        {
            string dataSource = new SqliteConnectionStringBuilder(connectionString).DataSource;

            if (!File.Exists(dataSource))
            {
                return new Error<DbConnectionError>(new DbConnectionError($"Database file not found: {dataSource}"));
            }

            using (SqliteConnection connection = new SqliteConnection(connectionString))
            {
                connection.Open();
                using SqliteCommand command = connection.CreateCommand();

                // Language=SQLite
                command.CommandText = "SELECT 1";
                command.ExecuteScalar();
                return Unit.Value;
            }
        }
        catch (Exception exception)
        {
            return new Error<DbConnectionError>(new DbConnectionError(exception.Message));
        }
    }
}
