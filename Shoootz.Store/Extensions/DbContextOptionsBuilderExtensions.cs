using Microsoft.EntityFrameworkCore;
using Shoootz.Store.Types;

namespace Shoootz.Store.Extensions;

public static class DbContextOptionsBuilderExtensions
{
    public static DbContextOptionsBuilder UseProvider(
        this DbContextOptionsBuilder optionsBuilder,
        ProviderType provider,
        string connectionString
    )
    {
        return provider switch
        {
            ProviderType.PostgreSql => optionsBuilder.UseNpgsql(connectionString, npgsqlOptions =>
                npgsqlOptions.MigrationsAssembly("Shoootz.Store.Adapter.PostgreSQL")
            ),
            _ => optionsBuilder.UseSqlite(connectionString, sqliteOptions =>
                sqliteOptions.MigrationsAssembly("Shoootz.Store.Adapter.SQLite")
            ),
        };
    }
}
