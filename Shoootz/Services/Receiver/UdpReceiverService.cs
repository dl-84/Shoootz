using System;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using Result;
using Result.Types;
using SettingsStore;
using Shoootz.Common.Factory;
using Shoootz.Models.Error;
using Shoootz.Models.Settings;

namespace Shoootz.Services.Receiver;

internal class UdpReceiverService(ISettingsStore<SettingsModel> settings) : ReceiverServiceBase
{
    private UdpClient? _client;

    public override Task<Result<Unit, ReceiverConnectionErrorModel>> ConnectAsync()
    {
        Disconnect();

        try
        {
            UdpClient client = UdpClientFactory.CreateBound(settings.Current.Receiver.Port);
            _client = client;

            CancellationToken cancellationToken = StartListening();
            _ = ReceiveLoopAsync(client, cancellationToken);

            return Task.FromResult<Result<Unit, ReceiverConnectionErrorModel>>(Unit.Value);
        }
        catch (Exception exception)
        {
            SetIsListening(false);

            return Task.FromResult<Result<Unit, ReceiverConnectionErrorModel>>(
                new Error<ReceiverConnectionErrorModel>(new ReceiverConnectionErrorModel(exception.Message))
            );
        }
    }

    public override void Disconnect()
    {
        base.Disconnect();
        _client?.Dispose();
        _client = null;
    }

    public override Result<Unit, ReceiverConnectionErrorModel> TestConnection()
    {
        try
        {
            using UdpClient client = UdpClientFactory.CreateBound(settings.Current.Receiver.Port);
            return Unit.Value;
        }
        catch (Exception exception)
        {
            return new Error<ReceiverConnectionErrorModel>(new ReceiverConnectionErrorModel(exception.Message));
        }
    }

    private async Task ReceiveLoopAsync(UdpClient client, CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                UdpReceiveResult result = await client.ReceiveAsync(cancellationToken).ConfigureAwait(false);

                RaiseShotRawDataReceived(result.Buffer);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (SocketException)
            {
                // Transient network errors (e.g. ICMP port-unreachable) are expected on UDP — keep listening.
            }
            catch (Exception)
            {
                // A single bad packet or subscriber error must not permanently kill the listener.
            }
        }

        StopListening(cancellationToken);
    }
}
