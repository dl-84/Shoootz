using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Shoootz.Store.Extensions;
using Shoootz.Store.Types;

namespace Shoootz.Store.Adapter.PostgreSQL;

public class PostgreSqlDesignTimeDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        DbContextOptionsBuilder<AppDbContext> optionsBuilder = new();
        optionsBuilder.UseProvider(ProviderType.PostgreSql, "Host=localhost;Database=migrations");
        return new AppDbContext(optionsBuilder.Options);
    }
}
