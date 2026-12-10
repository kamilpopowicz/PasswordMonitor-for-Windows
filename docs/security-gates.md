# Security Gates and Logging Data Classification

Tracking issue: #28.

## Mandatory Pass/Fail Gates for `v1.0.0`

| Gate | Requirement | Owning Code / Evidence | Status |
| --- | --- | --- | --- |
| **S1** | Code signing & isolated `release-signing` GitHub Environment | `.github/workflows/release.yml`, `tools/ManifestSigner` | Automated pipeline ready; requires GitHub secrets/cert before `1.0.0` |
| **S2** | Same-user IPC restricted strictly to current Windows user SID | `Platform/Ipc/SameUserNamedPipeChannel.cs` | Implemented; verify multi-user test on Windows |
| **S3** | Per-user owner-only ACLs + reparse-point rejection on cache/settings/logs | `Platform/Security/UserAclHelper.cs`, `PerUserFilePasswordStatusCache.cs`, `PerUserFileLogger.cs`, `PerUserSettingsStore.cs` | Implemented; verify ACLs on Windows |
| **S4** | Zero password leakage in logs, exceptions, CLI, cache, or IPC; buffer zeroing | `WindowsDomainPasswordChangeService.cs`, `PrivacyLogSanitizer.cs`, `SecurityNegative` tests | Implemented & unit-verified |
| **S5** | Ed25519 signed manifest + SHA-256 + HTTPS redirect allowlist + downgrade rejection | `UpdateManifestVerifier.cs`, `GitHubReleaseUpdateClient.cs`, `UpdateMonitorPolicyAndVerifierTests.cs` | Implemented & unit-verified |
| **S6** | Zero Credential Manager mutation & zero remote telemetry | `LocalDataCleanupService.cs`, `docs/windows-post-change-sso.md` | Verified by design & cleanup path guard tests |

## Logging Data Classification

- **Allowed**: `PM-AD-*`, `PM-PWD-*`, `PM-UPD-*`, `PM-IPC-*`, `PM-CACHE-*` codes, UTC timestamps, durations, `Live`/`OfflineCache` source, changed settings key names.
- **Masked**: username, domain FQDN, DC hostname, machine name, email addresses, LDAP DNs, user profile paths (`PrivacyLogSanitizer`).
- **Forbidden**: current/new/confirm passwords, Kerberos tickets, tokens, credential blobs, raw LDAP query payloads, full crash dumps from password-change flows.
