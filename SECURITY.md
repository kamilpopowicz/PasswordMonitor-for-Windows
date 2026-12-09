# Security Policy

## Supported Versions

PasswordMonitor for Windows is currently in pre-PROD development (`0.x.y`). Security support for stable releases begins with `1.0.x`.

| Version | Supported |
| --- | --- |
| 1.0.x (upcoming PROD) | Supported upon release |
| 0.x.y (pre-PROD) | Development / internal testing only |

## Reporting a Vulnerability

If you discover a potential security vulnerability in PasswordMonitor for Windows, please report it responsibly. **Do not open public GitHub issues, discussions, or pull requests for security vulnerabilities.**

### Private Reporting Channel

Report security vulnerabilities privately via GitHub Security Advisories:
[Report a vulnerability via GitHub Private Vulnerability Reporting](https://github.com/kamilpopowicz/PasswordMonitor-for-Windows/security/advisories/new)

### What to Include in Your Report

- **Application version**: exact version (e.g., `1.0.0`) and package version.
- **Windows version**: e.g., Windows 11 24H2 (build number) and architecture (`x64`/`arm64`).
- **Vulnerability type**: e.g., IPC privilege boundary, updater verification bypass, secret logging, ACL exposure.
- **Reproduction steps** and **impact** analysis.
- **Redacted diagnostics**: redact corporate domain names, usernames, hostnames, and secrets.

---

# Security Baseline & Updater Trust Model

PasswordMonitor for Windows handles corporate Active Directory identity states. Security gates are mandatory release blockers (#20, #28), not optional polish.

## Required Security Properties

- **100% Local & Zero Telemetry**: No analytics, tracking, or remote backends; only AD queries and verified GitHub Releases update checks.
- **Per-User Isolation**: Settings, offline cache, notification/update state, logs, IPC, and startup registration are strictly per Windows user with owner-only Windows ACLs.
- **Same-User IPC**: Any cross-process Named Pipe / IPC enforces current-user SID ACLs.
- **Zero Credential Manager Mutation**: The app never deletes or overwrites Windows Credential Manager entries (#12, #21).
- **Standard-User Operation**: Runs, starts at login, updates, and uninstalls without requiring local administrator privileges.

## Logging Data Classification

- **Allowed**: stable diagnostic codes (`PM-AD-*`, `PM-PWD-*`, `PM-UPD-*`, `PM-IPC-*`), general error classes, UTC timestamps, durations, retry counters, `Live`/`OfflineCache` source.
- **Masked**: username, domain FQDN, DC hostname, machine name, email addresses, LDAP paths/DNs.
- **Forbidden**: current/new/confirm passwords, Kerberos tickets, tokens, credential blobs, raw LDAP bind/query payloads, command-line secrets, full crash dumps from password-change flows.

## Updater Trust Model

The updater trusts ONLY:
- GitHub Releases over HTTPS with strict redirect host allowlisting
- A domain-separated Ed25519-signed manifest (`PasswordMonitorForWindowsUpdateManifest/v1`) verified against pinned public keys selected by `signingKeyID`
- SHA-256 payload integrity
- Windows Authenticode publisher identity (`publisherSubject`) and package identity (`packageIdentityName`)

The updater rejects tampered assets, forged manifests, downgrades, wrong platform/tag/version, unexpected hosts/non-HTTPS redirects, and unsigned payloads.

## Key Rotation & Pipeline Isolation

- Manifest signing private keys (`UPDATE_MANIFEST_PRIVATE_KEY_BASE64`) and Windows code-signing certificates live exclusively in the protected `release-signing` GitHub Environment (never accessible to PR or build/test jobs).
- Key rotation uses a temporary two-key overlap (`signingKeyID`) before retiring the older public key in a subsequent release.
- Immutable `v*` tags are protected by repository rulesets.

## High-Risk Areas Requiring Threat Model & Review Before `v1.0.0`

1. Active Directory reads (#6)
2. Domain password change & WER/memory handling (#11)
3. Post-change Windows credential / SSO behavior (#12)
4. Background worker & same-user IPC (#9)
5. Installer, updater, and release signing pipeline (#1, #15, #21, #22)
6. Logs, cache, and per-user ACLs (#7, #14)
