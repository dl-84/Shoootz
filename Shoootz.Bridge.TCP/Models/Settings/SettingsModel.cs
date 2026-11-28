using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text.Json.Serialization;
using Shoootz.Common.Models.Language;
using Shoootz.Common.Resources.Lang;

namespace Shoootz.Bridge.TCP.Models.Settings;

internal class SettingsModel : ILanguageSettings
{
    [JsonRequired]
    public bool AutoConnect { get; set; } = false;

    [JsonRequired]
    [AllowedValues(
        "de",
        "en",
        ErrorMessageResourceName = nameof(Messages.SettingsAllowedValuesError),
        ErrorMessageResourceType = typeof(Messages)
    )]
    public string CurrentLanguageCode { get; set; } = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;

    [JsonRequired]
    [Range(
        1,
        65535,
        ErrorMessageResourceName = nameof(Messages.SettingsRangeError),
        ErrorMessageResourceType = typeof(Messages)
    )]
    public int TcpPort { get; set; } = 30170;

    [JsonRequired]
    [Range(
        1,
        65535,
        ErrorMessageResourceName = nameof(Messages.SettingsRangeError),
        ErrorMessageResourceType = typeof(Messages)
    )]
    public int UdpPort { get; set; } = 30169;
}
