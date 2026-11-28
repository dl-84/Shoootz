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

    private CancellationToken _listeningToken;

    public event EventHandler<bool>? IsListeningChanged;

    public event EventHandler<byte[]>? ShotRawDataReceived;

    public bool IsListening { get; private set; }

    public abstract Task<Result<Unit, ReceiverConnectionErrorModel>> ConnectAsync();

    public virtual void Disconnect()
    {
        _cancellationTokenSource?.Cancel();
        _cancellationTokenSource?.Dispose();
        _cancellationTokenSource = null;
        _listeningToken = CancellationToken.None;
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
        _listeningToken = _cancellationTokenSource.Token;
        SetIsListening(true);

        return _listeningToken;
    }

    protected void StopListening(CancellationToken cancellationToken)
    {
        // The loop of an earlier connection ends late and must not reset the state of the current one.
        if (cancellationToken == _listeningToken)
        {
            SetIsListening(false);
        }
    }
}
