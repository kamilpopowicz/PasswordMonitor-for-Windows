# Threat Model — PasswordMonitor for Windows

Tracking issue: #20.

## Assets to Protect

1. User Active Directory password (in transit during `#11` password change and in memory).
2. Corporate directory topology (domain FQDN, DC hostnames, usernames, LDAP DNs).
3. Application binary integrity during auto-update (`#1`, `#15`).
4. Per-user local state (cache, settings, notification/update state, diagnostic logs).
5. Windows Credential Manager and unrelated user files.

## Trust Boundaries & Mitigations

| Threat | Attacker / Scenario | Mitigation |
| --- | --- | --- |
| **T1: Local co-user snooping** | Another Windows user on a shared workstation tries to read logs/cache/settings or inject IPC commands | Owner-only Windows ACLs (`UserAclHelper`), per-user SID-hashed Mutex and Named Pipe (`SameUserNamedPipeChannel` `PipeSecurity`), zero `ProgramData` / `HKLM` shared state. |
| **T2: Symlink / junction hijacking** | Local attacker plants a reparse point in `%LocalAppData%\PasswordMonitor` to redirect writes or deletions | `UserAclHelper.RejectReparsePoint` before every read/write/delete; `LocalDataCleanupService.IsSafeAppOwnedSubpath` blocks path traversal. |
| **T3: Tampered GitHub Release / MITM / downgrade** | Compromised CDN/redirect, proxy MITM, or forged release tag without the `release-signing` key | HTTPS-only host allowlist with manual redirect verification (`GitHubReleaseUpdateClient`), domain-separated Ed25519 manifest signature verified against pinned keys (`UpdateManifestVerifier`), SHA-256 check, strict SemVer downgrade rejection. |
| **T4: Secret leakage in diagnostics** | Passwords, emails, `DOMAIN\user`, or LDAP DNs printed during AD/password failures | `WindowsDomainPasswordChangeService` zeroes `char[]` buffers in `finally` and logs only `PM-PWD-*` codes; `PrivacyLogSanitizer` redacts PII and escapes `\0`/`\r`/`\n`/ANSI; no stdout mirroring in Release. |
| **T5: Destructive cleanup / credential loss** | Delete Local Data or uninstall corrupts Windows Credential Manager or unrelated files | Cleanup targets only the 4 explicit app-owned subdirectories (`Cache`, `Logs`, `Settings`, `State`) and removes only `PasswordMonitorForWindows` HKCU startup entry. |

## Residual Risk

Compromise of the GitHub `release-signing` private Ed25519 key or Windows Authenticode signing certificate would allow an attacker to sign malicious updates until key rotation (`signingKeyID` overlap) is executed.
