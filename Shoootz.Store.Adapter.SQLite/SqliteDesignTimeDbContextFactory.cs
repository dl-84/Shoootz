using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Shoootz.Store.Extensions;
using Shoootz.Store.Types;

namespace Shoootz.Store.Adapter.SQLite;

public class SqliteDesignTimeDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        DbContextOptionsBuilder<AppDbContext> optionsBuilder = new();
        optionsBuilder.UseProvider(ProviderType.Sqlite, "Data Source=migrations.db");
        return new AppDbContext(optionsBuilder.Options);
    }
}
