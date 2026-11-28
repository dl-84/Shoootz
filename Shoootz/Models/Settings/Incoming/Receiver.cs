using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Shoootz.Common.Resources.Lang;

namespace Shoootz.Models.Settings.Incoming;

internal class Receiver
{
    [JsonRequired]
    public bool AutoConnect { get; set; }

    public string Host { get; set; } = "192.168.0.101";

    [JsonRequired]
    [Range(
        1,
        65535,
        ErrorMessageResourceName = nameof(Messages.SettingsRangeError),
        ErrorMessageResourceType = typeof(Messages)
    )]
    public int Port { get; set; } = 30169;

    [JsonRequired]
    public ReceiverType Type { get; set; } = ReceiverType.Udp;
}
