using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text.Json.Serialization;
using Shoootz.Common.Models.Language;
using Shoootz.Models.Settings.Database;
using Shoootz.Models.Settings.Incoming;

namespace Shoootz.Models.Settings;

internal class SettingsModel : ILanguageSettings
{
    [JsonRequired]
    [AllowedValues("de", "en")]
    public string CurrentLanguageCode { get; set; } = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;

    [JsonRequired]
    public DatabaseConnection DatabaseConnection { get; init; } = new();

    [JsonRequired]
    public Receiver Receiver { get; init; } = new();
}
