using System.IO;
using System.Text.Json.Serialization;
using SettingsStore.Services;
using Shoootz.Store.Types;

namespace Shoootz.Models.Settings.Database;

internal class DatabaseConnection
{
    public static string DefaultDbFile => Path.Combine(PathService.AppDataBase, PathService.AppName + ".db");

    [JsonRequired]
    public string ConnectionString { get; set; } = $"Data Source={DefaultDbFile}";

    [JsonRequired]
    public ProviderType Provider { get; set; } = ProviderType.Sqlite;
}
