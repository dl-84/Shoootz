using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text.Json.Serialization;
using Shoootz.Common.Models.Language;

namespace Shoootz.Bridge.TCP.Models.Settings;

internal class SettingsModel : ILanguageSettings
{
    [JsonRequired]
    public bool AutoConnect { get; set; } = false;

    [JsonRequired]
    [AllowedValues("de", "en")]
    public string CurrentLanguageCode { get; set; } = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;

    [JsonRequired]
    [Range(1, 65535)]
    public int TcpPort { get; set; } = 30170;

    [JsonRequired]
    [Range(1, 65535)]
    public int UdpPort { get; set; } = 30169;
}
