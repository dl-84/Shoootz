using System;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Threading;
using Result;
using Result.Types;
using Shoootz.Models.Error;

namespace Shoootz.Services.Receiver;

internal abstract class ReceiverServiceBase : IReceiverService
{
    private CancellationTokenSource? _cancellationTokenSource;

    public event EventHandler<bool>? IsListeningChanged;

    public event EventHandler<byte[]>? ShotRawDataReceived;

    public bool IsListening { get; private set; }

    public abstract Task<Result<Unit, ReceiverConnectionErrorModel>> ConnectAsync();

    public virtual void Disconnect()
    {
        _cancellationTokenSource?.Cancel();
        _cancellationTokenSource?.Dispose();
        _cancellationTokenSource = null;
        SetIsListening(false);
    }

    public void Dispose() => Disconnect();

    public abstract Result<Unit, ReceiverConnectionErrorModel> TestConnection();

    protected void RaiseShotRawDataReceived(byte[] data) => ShotRawDataReceived?.Invoke(this, data);

    protected void SetIsListening(bool value)
    {
        if (IsListening == value)
        {
            return;
        }

        IsListening = value;

        // Raised on the UI thread, the reception loops run on background threads and subscribers update bindings.
        Dispatcher.UIThread.Post(() => IsListeningChanged?.Invoke(this, value));
    }

    protected CancellationToken StartListening()
    {
        _cancellationTokenSource = new CancellationTokenSource();
        SetIsListening(true);

        return _cancellationTokenSource.Token;
    }
}
