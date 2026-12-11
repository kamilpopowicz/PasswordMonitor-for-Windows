using System.IO.Pipes;
using System.Runtime.Versioning;
using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;

namespace PasswordMonitor.Windows.Platform.Ipc;

/// <summary>
/// Same-user Named Pipe channel enforcing a strict Windows SID ACL (Security Gate S2).
/// Never transmits passwords or secrets; only lightweight control commands (e.g., "ACTIVATE", "REFRESH").
/// </summary>
[SupportedOSPlatform("windows10.0.19041.0")]
public static class SameUserNamedPipeChannel
{
    public static string GetPerUserPipeName()
    {
        using WindowsIdentity identity = WindowsIdentity.GetCurrent();
        string sid = identity.User?.Value ?? Environment.UserName;
        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(sid));
        return $"PasswordMonitor.Windows.Ipc.{Convert.ToHexString(hash.AsSpan(0, 8))}";
    }

    public static NamedPipeServerStream CreateSameUserServer(string? pipeName = null)
    {
        using WindowsIdentity identity = WindowsIdentity.GetCurrent();
        SecurityIdentifier currentUser = identity.User
            ?? throw new UnauthorizedAccessException("Unable to resolve current Windows user SID for IPC ACL.");

        var pipeSecurity = new PipeSecurity();
        pipeSecurity.AddAccessRule(new PipeAccessRule(
            currentUser,
            PipeAccessRights.FullControl,
            AccessControlType.Allow));

        return NamedPipeServerStreamAcl.Create(
            pipeName ?? GetPerUserPipeName(),
            PipeDirection.InOut,
            maxNumberOfServerInstances: 1,
            PipeTransmissionMode.Byte,
            PipeOptions.Asynchronous,
            inBufferSize: 4096,
            outBufferSize: 4096,
            pipeSecurity);
    }

    public static async Task<bool> TrySendCommandAsync(string command, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(command))
        {
            return false;
        }

        try
        {
            using var client = new NamedPipeClientStream(".", GetPerUserPipeName(), PipeDirection.Out, PipeOptions.Asynchronous);
            await client.ConnectAsync(1500, cancellationToken).ConfigureAwait(false);
            byte[] payload = Encoding.UTF8.GetBytes(command.Trim());
            await client.WriteAsync(payload, cancellationToken).ConfigureAwait(false);
            await client.FlushAsync(cancellationToken).ConfigureAwait(false);
            return true;
        }
        catch (TimeoutException)
        {
            return false;
        }
        catch (IOException)
        {
            return false;
        }
    }
}
