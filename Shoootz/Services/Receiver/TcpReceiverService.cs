using System;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using Result;
using Result.Types;
using SettingsStore;
using Shoootz.Common.Extensions;
using Shoootz.Models.Error;
using Shoootz.Models.Settings;

namespace Shoootz.Services.Receiver;

internal class TcpReceiverService(ISettingsStore<SettingsModel> settings) : ReceiverServiceBase
{
    private const int ConnectTimeoutMilliseconds = 5000;

    private TcpClient? _client;

    public override async Task<Result<Unit, ReceiverConnectionErrorModel>> ConnectAsync()
    {
        Disconnect();

        TcpClient client = new();

        try
        {
            using CancellationTokenSource timeoutTokenSource = new(ConnectTimeoutMilliseconds);

            await client.ConnectAsync(
                settings.Current.Receiver.Host,
                settings.Current.Receiver.Port,
                timeoutTokenSource.Token
            );

            _client = client;

            CancellationToken cancellationToken = StartListening();
            _ = ReceiveLoopAsync(client, cancellationToken);

            return Unit.Value;
        }
        catch (Exception exception)
        {
            client.Dispose();
            SetIsListening(false);
            return new Error<ReceiverConnectionErrorModel>(new ReceiverConnectionErrorModel(exception.Message));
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
            using TcpClient client = new();
            client.Connect(settings.Current.Receiver.Host, settings.Current.Receiver.Port);

            return Unit.Value;
        }
        catch (Exception exception)
        {
            return new Error<ReceiverConnectionErrorModel>(new ReceiverConnectionErrorModel(exception.Message));
        }
    }

    private async Task ReceiveLoopAsync(TcpClient client, CancellationToken cancellationToken)
    {
        try
        {
            NetworkStream stream = client.GetStream();

            while (!cancellationToken.IsCancellationRequested)
            {
                byte[] payload = await stream.ReadBridgeMessageAsync(cancellationToken).ConfigureAwait(false);
                RaiseShotRawDataReceived(payload);
            }
        }
        catch (OperationCanceledException)
        {
            // Disconnect() was called.
        }
        catch (Exception)
        {
            // Connection dropped - fall through to clean up below.
        }
        finally
        {
            StopListening(cancellationToken);
        }
    }
}
