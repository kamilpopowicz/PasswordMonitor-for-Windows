using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace PasswordMonitor.Windows.Platform.Directory;

[SupportedOSPlatform("windows10.0.19041.0")]
internal static class DomainDiscoveryInterop
{
    internal const uint NetJoinStatusSuccess = 0;

    internal enum NetJoinStatus
    {
        NetSetupUnknownStatus = 0,
        NetSetupUnjoined = 1,
        NetSetupWorkgroupName = 2,
        NetSetupDomainName = 3
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    internal struct DomainControllerInfo
    {
        public string? DomainControllerName;
        public string? DomainControllerAddress;
        public uint DomainControllerAddressType;
        public Guid DomainGuid;
        public string? DomainName;
        public string? DnsForestName;
        public uint Flags;
        public string? DcSiteName;
        public string? ClientSiteName;
    }

    [DllImport("netapi32.dll", CharSet = CharSet.Unicode)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static extern uint NetGetJoinInformation(
        string? server,
        out nint nameBuffer,
        out NetJoinStatus bufferType);

    [DllImport("netapi32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static extern uint NetApiBufferFree(nint buffer);

    [DllImport("netapi32.dll", CharSet = CharSet.Unicode)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static extern uint DsGetDcName(
        string? computerName,
        string? domainName,
        nint domainGuid,
        string? siteName,
        uint flags,
        out nint domainControllerInfo);

    [DllImport("netapi32.dll", CharSet = CharSet.Unicode)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static extern int NetGetAadJoinInformation(
        string? tenantId,
        out nint joinInfo);

    [DllImport("netapi32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static extern void NetFreeAadJoinInformation(nint joinInfo);

    internal static (NetJoinStatus Status, string? Name) GetJoinInfo()
    {
        nint buffer = nint.Zero;
        try
        {
            uint result = NetGetJoinInformation(null, out buffer, out NetJoinStatus status);
            if (result != NetJoinStatusSuccess)
            {
                return (NetJoinStatus.NetSetupUnknownStatus, null);
            }

            string? name = buffer != nint.Zero ? Marshal.PtrToStringUni(buffer) : null;
            return (status, name);
        }
        finally
        {
            if (buffer != nint.Zero)
            {
                _ = NetApiBufferFree(buffer);
            }
        }
    }

    internal static bool IsEntraJoined()
    {
        nint joinInfo = nint.Zero;
        try
        {
            int hr = NetGetAadJoinInformation(null, out joinInfo);
            return hr == 0 && joinInfo != nint.Zero;
        }
        catch (EntryPointNotFoundException)
        {
            return false;
        }
        finally
        {
            if (joinInfo != nint.Zero)
            {
                NetFreeAadJoinInformation(joinInfo);
            }
        }
    }

    internal static (bool Reachable, string? DcHost, string? DomainDnsName) DiscoverDomainController()
    {
        const uint DsDirectoryServiceRequired = 0x00000010;
        const uint DsReturnDnsName = 0x40000000;

        nint dcInfoPtr = nint.Zero;
        try
        {
            uint result = DsGetDcName(
                computerName: null,
                domainName: null,
                domainGuid: nint.Zero,
                siteName: null,
                flags: DsDirectoryServiceRequired | DsReturnDnsName,
                out dcInfoPtr);

            if (result != NetJoinStatusSuccess || dcInfoPtr == nint.Zero)
            {
                return (false, null, null);
            }

            DomainControllerInfo info = Marshal.PtrToStructure<DomainControllerInfo>(dcInfoPtr);
            string? dcHost = info.DomainControllerName?.TrimStart('\\');
            return (!string.IsNullOrWhiteSpace(dcHost), dcHost, info.DomainName);
        }
        finally
        {
            if (dcInfoPtr != nint.Zero)
            {
                _ = NetApiBufferFree(dcInfoPtr);
            }
        }
    }
}
