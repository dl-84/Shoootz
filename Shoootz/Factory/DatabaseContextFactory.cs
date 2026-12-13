using Microsoft.EntityFrameworkCore;
using SettingsStore;
using Shoootz.Models.Settings;
using Shoootz.Models.Settings.Database;
using Shoootz.Store;
using Shoootz.Store.Extensions;

namespace Shoootz.Factory;

internal class DatabaseContextFactory(ISettingsStore<SettingsModel> settingsStore) : IDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext()
    {
        DatabaseConnection databaseConnection = settingsStore.Current.DatabaseConnection;
        DbContextOptionsBuilder<AppDbContext> builder = new DbContextOptionsBuilder<AppDbContext>();
        builder.UseProvider(databaseConnection.Provider, databaseConnection.ConnectionString);

        return new AppDbContext(builder.Options);
    }
}
