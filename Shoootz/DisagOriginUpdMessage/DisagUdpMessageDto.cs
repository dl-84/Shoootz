using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Shoootz.DisagOriginUpdMessage;

public class DisagUdpMessageDto
{
    [JsonConverter(typeof(DisagShotListConverter))]
    public List<DisagShotDto?>? Objects { get; set; }
}
