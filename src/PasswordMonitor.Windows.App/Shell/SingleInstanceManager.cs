using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;

namespace PasswordMonitor.Windows.App.Shell;

/// <summary>
/// Enforces per-user single-instance behavior and wakes the primary instance when a second launch occurs.
/// </summary>
public sealed class SingleInstanceManager : IDisposable
{
    private readonly Mutex _mutex;
    private readonly EventWaitHandle _activationEvent;
    private CancellationTokenSource? _listenerCts;
    private Thread? _listenerThread;
    private bool _disposed;

    public SingleInstanceManager()
    {
        string userHash = BuildPerUserHash();
        _mutex = new Mutex(initiallyOwned: true, name: $"Local\\PasswordMonitor.Windows.SingleInstance.{userHash}", out bool createdNew);
        _activationEvent = new EventWaitHandle(
            initialState: false,
            mode: EventResetMode.AutoReset,
            name: $"Local\\PasswordMonitor.Windows.Activate.{userHash}");
        IsPrimaryInstance = createdNew;
    }

    public bool IsPrimaryInstance { get; }

    public void SignalPrimaryInstance()
    {
        if (_disposed)
        {
            return;
        }

        try
        {
            _ = _activationEvent.Set();
        }
        catch (ObjectDisposedException)
        {
            // Ignore shutdown races.
        }
    }

    public void StartActivationListener(Action onSecondInstanceActivated)
    {
        ArgumentNullException.ThrowIfNull(onSecondInstanceActivated);
        if (!IsPrimaryInstance || _disposed || _listenerThread is not null)
        {
            return;
        }

        _listenerCts = new CancellationTokenSource();
        CancellationToken token = _listenerCts.Token;

        _listenerThread = new Thread(() =>
        {
            WaitHandle[] handles = [_activationEvent, token.WaitHandle];
            while (!token.IsCancellationRequested)
            {
                try
                {
                    int signaled = WaitHandle.WaitAny(handles);
                    if (signaled == 0 && !token.IsCancellationRequested)
                    {
                        onSecondInstanceActivated();
                    }
                    else
                    {
                        break;
                    }
                }
                catch (ObjectDisposedException)
                {
                    break;
                }
            }
        })
        {
            IsBackground = true,
            Name = "PasswordMonitor.SingleInstanceListener"
        };

        _listenerThread.Start();
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _listenerCts?.Cancel();
        _listenerCts?.Dispose();
        _activationEvent.Dispose();

        if (IsPrimaryInstance)
        {
            try
            {
                _mutex.ReleaseMutex();
            }
            catch (ApplicationException)
            {
                // Ignore if already released on shutdown.
            }
        }

        _mutex.Dispose();
    }

    private static string BuildPerUserHash()
    {
        using WindowsIdentity identity = WindowsIdentity.GetCurrent();
        string sid = identity.User?.Value ?? Environment.UserName;
        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(sid));
        return Convert.ToHexString(hash.AsSpan(0, 8));
    }
}
