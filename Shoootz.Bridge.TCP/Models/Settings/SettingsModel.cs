using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text.Json.Serialization;
using Shoootz.Common.Constants;
using Shoootz.Common.Models.Language;
using Shoootz.Common.Resources.Lang;

namespace Shoootz.Bridge.TCP.Models.Settings;

internal class SettingsModel : ILanguageSettings
{
    [JsonRequired]
    public bool AutoConnect { get; set; } = false;

    [JsonRequired]
    [AllowedValues(
        LanguageCodes.German,
        LanguageCodes.English,
        ErrorMessageResourceName = nameof(Messages.SettingsAllowedValuesError),
        ErrorMessageResourceType = typeof(Messages)
    )]
    public string CurrentLanguageCode { get; set; } = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;

    [JsonRequired]
    [Range(
        1,
        NetworkPorts.Maximum,
        ErrorMessageResourceName = nameof(Messages.SettingsRangeError),
        ErrorMessageResourceType = typeof(Messages)
    )]
    public int TcpPort { get; set; } = NetworkPorts.DefaultTcp;

    [JsonRequired]
    [Range(
        1,
        NetworkPorts.Maximum,
        ErrorMessageResourceName = nameof(Messages.SettingsRangeError),
        ErrorMessageResourceType = typeof(Messages)
    )]
    public int UdpPort { get; set; } = NetworkPorts.DefaultUdp;
}
