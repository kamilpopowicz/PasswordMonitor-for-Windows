using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;

namespace PasswordMonitor.Windows.App.Shell;

/// <summary>
/// Enforces per-user single-instance behavior without blocking other Windows users on the same machine.
/// </summary>
public sealed class SingleInstanceManager : IDisposable
{
    private readonly Mutex _mutex;

    public SingleInstanceManager()
    {
        string mutexName = BuildPerUserMutexName();
        _mutex = new Mutex(initiallyOwned: true, name: mutexName, out bool createdNew);
        IsPrimaryInstance = createdNew;
    }

    public bool IsPrimaryInstance { get; }

    public void Dispose()
    {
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

    private static string BuildPerUserMutexName()
    {
        using WindowsIdentity identity = WindowsIdentity.GetCurrent();
        string sid = identity.User?.Value ?? Environment.UserName;
        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(sid));
        return $"Local\\PasswordMonitor.Windows.SingleInstance.{Convert.ToHexString(hash.AsSpan(0, 8))}";
    }
}
