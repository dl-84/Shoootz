using System.ComponentModel;

namespace Shoootz.Bridge.TCP.Services.Bridge;

internal interface IBridgeService : INotifyPropertyChanged
{
    int ConnectedClientCount { get; }

    bool IsRunning { get; }

    string? LastError { get; }

    int PacketsRelayedCount { get; }

    void Start();

    void Stop();
}
