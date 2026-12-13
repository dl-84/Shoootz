using System;

namespace Shoootz.Models.Udp;

internal class UdpRawModel
{
    public required string RawData { get; init; }

    public required DateTime Timestamp { get; init; }
}
