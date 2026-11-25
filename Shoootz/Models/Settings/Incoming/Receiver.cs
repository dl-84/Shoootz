using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Shoootz.Models.Settings.Incoming;

internal class Receiver
{
    public const string DefaultHost = "192.168.0.101";

    [JsonRequired]
    public bool AutoConnect { get; set; }

    public string? Host { get; set; } = DefaultHost;

    [JsonRequired]
    [Range(1, 65535)]
    public int Port { get; set; } = 30169;

    [JsonRequired]
    public ReceiverType Type { get; set; } = ReceiverType.Udp;
}
