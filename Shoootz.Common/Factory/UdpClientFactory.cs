using System.Net;
using System.Net.Sockets;

namespace Shoootz.Common.Factory;

public static class UdpClientFactory
{
    public static UdpClient CreateBound(int port)
    {
        UdpClient client = new();
        client.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
        client.Client.Bind(new IPEndPoint(IPAddress.Any, port));

        return client;
    }
}
