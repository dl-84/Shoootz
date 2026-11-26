using System.Buffers.Binary;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace Shoootz.Common.Extensions;

public static class BridgeProtocolExtensions
{
    private const int PrefixLength = 4;

    public static async Task<byte[]> ReadBridgeMessageAsync(this Stream stream, CancellationToken cancellationToken)
    {
        byte[] prefix = new byte[PrefixLength];
        await stream.ReadExactlyAsync(prefix, cancellationToken);

        byte[] payload = new byte[BinaryPrimitives.ReadInt32BigEndian(prefix)];
        await stream.ReadExactlyAsync(payload, cancellationToken);

        return payload;
    }

    public static byte[] ToBridgeMessage(this byte[] payload)
    {
        byte[] message = new byte[PrefixLength + payload.Length];
        BinaryPrimitives.WriteInt32BigEndian(message, payload.Length);
        payload.CopyTo(message, PrefixLength);

        return message;
    }
}
