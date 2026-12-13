using System.Buffers.Binary;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Shoootz.Common.Resources.Lang;
using Shoootz.Common.Services.Localization;

namespace Shoootz.Common.Extensions;

public static class BridgeProtocolExtensions
{
    private const int MaxPayloadLength = 65535;

    private const int PrefixLength = 4;

    public static async Task<byte[]> ReadBridgeMessageAsync(this Stream stream, CancellationToken cancellationToken)
    {
        byte[] prefix = new byte[PrefixLength];
        await stream.ReadExactlyAsync(prefix, cancellationToken);

        int payloadLength = BinaryPrimitives.ReadInt32BigEndian(prefix);

        if (payloadLength is < 0 or > MaxPayloadLength)
        {
            throw new InvalidDataException(
                string.Format(LocalizationService.Instance[nameof(Messages.InvalidBridgeMessageLength)], payloadLength)
            );
        }

        byte[] payload = new byte[payloadLength];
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
