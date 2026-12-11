using System.DirectoryServices.Protocols;
using System.Globalization;
using System.Runtime.Versioning;
using System.Security.Principal;
using PasswordMonitor.Windows.Core.Diagnostics;
using PasswordMonitor.Windows.Core.Directory;
using PasswordMonitor.Windows.Core.Domain;
using PasswordMonitor.Windows.Core.State;

namespace PasswordMonitor.Windows.Platform.Directory;

[SupportedOSPlatform("windows10.0.19041.0")]
public sealed class WindowsActiveDirectoryProvider : IActiveDirectoryProvider
{
    private static readonly string[] UserAttributes =
    [
        "pwdLastSet",
        "userAccountControl",
        "msDS-UserPasswordExpiryTimeComputed"
    ];

    private readonly ILogSanitizer _sanitizer;
    private readonly TimeProvider _timeProvider;

    public WindowsActiveDirectoryProvider(
        ILogSanitizer? sanitizer = null,
        TimeProvider? timeProvider = null)
    {
        _sanitizer = sanitizer ?? new PrivacyLogSanitizer();
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public Task<IdentityEnvironmentMode> DetectIdentityEnvironmentAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        (DomainDiscoveryInterop.NetJoinStatus status, _) = DomainDiscoveryInterop.GetJoinInfo();
        bool entraJoined = DomainDiscoveryInterop.IsEntraJoined();

        IdentityEnvironmentMode mode = status switch
        {
            DomainDiscoveryInterop.NetJoinStatus.NetSetupDomainName when entraJoined => IdentityEnvironmentMode.HybridEntraAd,
            DomainDiscoveryInterop.NetJoinStatus.NetSetupDomainName => IdentityEnvironmentMode.ClassicAdDomain,
            _ when entraJoined => IdentityEnvironmentMode.EntraCloudOnly,
            DomainDiscoveryInterop.NetJoinStatus.NetSetupWorkgroupName or DomainDiscoveryInterop.NetJoinStatus.NetSetupUnjoined => IdentityEnvironmentMode.LocalWorkgroup,
            _ => IdentityEnvironmentMode.Unknown
        };

        return Task.FromResult(mode);
    }

    public Task<DirectoryReadResult> ReadCurrentUserPasswordStatusAsync(
        int configuredMaxPasswordAgeDays,
        CancellationToken cancellationToken = default)
    {
        return Task.Run(() => ReadCurrentUserSync(configuredMaxPasswordAgeDays, cancellationToken), cancellationToken);
    }

    private DirectoryReadResult ReadCurrentUserSync(int configuredMaxPasswordAgeDays, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        IdentityEnvironmentMode mode = DetectIdentityEnvironmentAsync(cancellationToken).GetAwaiter().GetResult();
        if (mode == IdentityEnvironmentMode.LocalWorkgroup)
        {
            return new DirectoryReadResult(false, mode, null, DiagnosticCode.AdNoDomain);
        }

        if (mode == IdentityEnvironmentMode.EntraCloudOnly)
        {
            return new DirectoryReadResult(false, mode, null, DiagnosticCode.AdUnsupportedEntraOnly);
        }

        (bool dcReachable, string? dcHost, string? domainDns) = DomainDiscoveryInterop.DiscoverDomainController();
        if (!dcReachable || string.IsNullOrWhiteSpace(dcHost))
        {
            return new DirectoryReadResult(false, mode, null, DiagnosticCode.AdDcUnavailable);
        }

        using WindowsIdentity currentUser = WindowsIdentity.GetCurrent();
        string? userSid = currentUser.User?.Value;
        if (string.IsNullOrWhiteSpace(userSid))
        {
            return new DirectoryReadResult(false, mode, null, DiagnosticCode.AdUserNotFound);
        }

        try
        {
            using var connection = new LdapConnection(new LdapDirectoryIdentifier(dcHost));
            connection.AuthType = AuthType.Negotiate;
            connection.SessionOptions.ProtocolVersion = 3;
            connection.SessionOptions.Signing = true;
            connection.SessionOptions.Sealing = true;
            connection.Timeout = TimeSpan.FromSeconds(25);
            connection.Bind();

            cancellationToken.ThrowIfCancellationRequested();

            // Query RootDSE for defaultNamingContext
            var rootRequest = new SearchRequest(
                distinguishedName: string.Empty,
                ldapFilter: "(objectClass=*)",
                SearchScope.Base,
                "defaultNamingContext");
            var rootResponse = (SearchResponse)connection.SendRequest(rootRequest);
            string? namingContext = rootResponse.Entries.Count > 0
                ? ExtractSingleString(rootResponse.Entries[0], "defaultNamingContext")
                : null;

            if (string.IsNullOrWhiteSpace(namingContext))
            {
                return new DirectoryReadResult(false, mode, null, DiagnosticCode.AdReadFailed);
            }

            // Look up current user strictly by SID (no unescaped username injection possible)
            var userRequest = new SearchRequest(
                distinguishedName: namingContext,
                ldapFilter: $"(objectSid={userSid})",
                SearchScope.Subtree,
                UserAttributes);
            userRequest.SizeLimit = 1;

            var userResponse = (SearchResponse)connection.SendRequest(userRequest);
            if (userResponse.Entries.Count == 0)
            {
                return new DirectoryReadResult(false, mode, null, DiagnosticCode.AdUserNotFound);
            }

            SearchResultEntry entry = userResponse.Entries[0];
            int uac = ExtractInt(entry, "userAccountControl");
            long pwdLastSetRaw = ExtractLong(entry, "pwdLastSet");
            long? computedExpiryRaw = ExtractNullableLong(entry, "msDS-UserPasswordExpiryTimeComputed");

            FileTimeConversionResult pwdLastSet = WindowsFileTimeConverter.ConvertPwdLastSet(pwdLastSetRaw, uac);
            DateTimeOffset nowUtc = _timeProvider.GetUtcNow();
            string maskedDomain = _sanitizer.MaskIdentifier(domainDns);

            if (pwdLastSet.AccountFlag != PasswordAccountFlag.Normal)
            {
                var flaggedSnapshot = new PasswordStatusSnapshot(
                    LastSetUtc: null,
                    ExpirationUtc: null,
                    Source: PasswordDataSource.Live,
                    FetchedAtUtc: nowUtc,
                    ComputedFromAdPolicy: computedExpiryRaw.HasValue,
                    AccountFlag: pwdLastSet.AccountFlag,
                    MaskedDomainHint: maskedDomain);
                return new DirectoryReadResult(true, mode, flaggedSnapshot, null);
            }

            DateTimeOffset? expiryUtc = null;
            bool computedFromAd = false;

            if (computedExpiryRaw.HasValue)
            {
                FileTimeConversionResult computed = WindowsFileTimeConverter.ConvertComputedExpiry(computedExpiryRaw.Value, uac);
                if (computed.AccountFlag != PasswordAccountFlag.Normal)
                {
                    var flaggedSnapshot = new PasswordStatusSnapshot(
                        LastSetUtc: pwdLastSet.UtcDateTime,
                        ExpirationUtc: null,
                        Source: PasswordDataSource.Live,
                        FetchedAtUtc: nowUtc,
                        ComputedFromAdPolicy: true,
                        AccountFlag: computed.AccountFlag,
                        MaskedDomainHint: maskedDomain);
                    return new DirectoryReadResult(true, mode, flaggedSnapshot, null);
                }

                expiryUtc = computed.UtcDateTime;
                computedFromAd = expiryUtc.HasValue;
            }

            if (expiryUtc is null && pwdLastSet.UtcDateTime.HasValue)
            {
                int safeAgeDays = Math.Max(1, configuredMaxPasswordAgeDays);
                expiryUtc = pwdLastSet.UtcDateTime.Value.AddDays(safeAgeDays);
            }

            var snapshot = new PasswordStatusSnapshot(
                LastSetUtc: pwdLastSet.UtcDateTime,
                ExpirationUtc: expiryUtc,
                Source: PasswordDataSource.Live,
                FetchedAtUtc: nowUtc,
                ComputedFromAdPolicy: computedFromAd,
                AccountFlag: PasswordAccountFlag.Normal,
                MaskedDomainHint: maskedDomain);

            return new DirectoryReadResult(true, mode, snapshot, null);
        }
        catch (LdapException ex) when (ex.ErrorCode is 81 or 85) // ServerDown or Timeout
        {
            return new DirectoryReadResult(false, mode, null, DiagnosticCode.AdDcUnavailable);
        }
        catch (LdapException ex) when (ex.ErrorCode == 50) // InsufficientAccessRights
        {
            return new DirectoryReadResult(false, mode, null, DiagnosticCode.AdPermissionDenied);
        }
        catch (LdapException)
        {
            return new DirectoryReadResult(false, mode, null, DiagnosticCode.AdReadFailed);
        }
    }

    private static string? ExtractSingleString(SearchResultEntry entry, string attributeName)
    {
        if (!entry.Attributes.Contains(attributeName) || entry.Attributes[attributeName].Count == 0)
        {
            return null;
        }

        return entry.Attributes[attributeName][0]?.ToString();
    }

    private static int ExtractInt(SearchResultEntry entry, string attributeName)
    {
        string? raw = ExtractSingleString(entry, attributeName);
        return int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out int value) ? value : 0;
    }

    private static long ExtractLong(SearchResultEntry entry, string attributeName)
    {
        string? raw = ExtractSingleString(entry, attributeName);
        return long.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out long value) ? value : 0L;
    }

    private static long? ExtractNullableLong(SearchResultEntry entry, string attributeName)
    {
        string? raw = ExtractSingleString(entry, attributeName);
        return long.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out long value) ? value : null;
    }
}
