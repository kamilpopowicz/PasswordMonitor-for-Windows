<p align="center">
  <strong>English</strong> · <a href="README.pl.md">Polski</a>
</p>

<h1 align="center">PasswordMonitor for Windows</h1>

<p align="center">
  Native Windows 10/11 system tray application for monitoring Active Directory password expiration, shifting reminders around weekends and public holidays, avoiding weekend lockouts (<strong>Weekend Guard</strong>), and changing AD passwords safely.
</p>

<p align="center">
  <a href="https://github.com/kamilpopowicz/PasswordMonitor-for-Windows/releases"><img src="https://img.shields.io/github/v/release/kamilpopowicz/PasswordMonitor-for-Windows?include_prereleases&display_name=tag&sort=semver" alt="Latest Release" /></a>
  <a href="https://github.com/kamilpopowicz/PasswordMonitor-for-Windows/actions/workflows/pr-tests.yml"><img src="https://img.shields.io/github/actions/workflow/status/kamilpopowicz/PasswordMonitor-for-Windows/pr-tests.yml?branch=main&label=PR%20Tests" alt="PR Tests CI" /></a>
  <img src="https://img.shields.io/badge/Windows-10%20%2F%2011%20(19041%2B)-0078D4?logo=windows&logoColor=white" alt="Platform: Windows 10/11" />
  <img src="https://img.shields.io/badge/.NET-10%20LTS%20%7C%20WinUI%203-512BD4?logo=dotnet&logoColor=white" alt="Framework: .NET 10 LTS & WinUI 3" />
  <a href="LICENSE"><img src="https://img.shields.io/github/license/kamilpopowicz/PasswordMonitor-for-Windows" alt="License: MIT" /></a>
  <a href="#installation"><img src="https://img.shields.io/badge/Install-Quick%20Start-2EA043" alt="Install PasswordMonitor for Windows" /></a>
</p>

> **Pre-PROD Release Candidate (`0.9.x`)**: Feature implementation and automated CI verification are at parity with [PasswordMonitor for macOS](https://github.com/kamilpopowicz/PasswordMonitor) (`v1.13.0` + 24-hour update check cooldown + offline holiday shifts + in-app FAQ). Final `v1.0.0` PROD publication awaits physical Windows Active Directory lab sign-off ([QA Matrix](docs/qa-matrix.md), [#30](https://github.com/kamilpopowicz/PasswordMonitor-for-Windows/issues/30)) and release code-signing setup.

---

## Key Features

### Expiry Monitoring, Weekend Guard & Offline Holiday Shift

- **Live Countdown**: Displays remaining time in days, in hours when under 24 hours, and in minutes when under 1 hour, alongside the exact expiration date, day of the week, and password lifetime progress bar.
- **Weekend Guard**: When password expiration falls between Friday 16:00 and Monday 08:00:00, the weekday is highlighted in bold red so you can change your password before leaving work and avoid weekend or Monday morning lockouts.
- **Offline Weekend & Public Holiday Shift**: When the first reminder day (`expirationDate - warningThresholdDays`) falls on a weekend or public holiday, PasswordMonitor automatically shifts the effective warning threshold earlier to the preceding working day plus a configurable extra buffer (`0`–`5` working days, default `1`).
  - **100% offline & deterministic** (zero network/API calls) with built-in calendars for **Auto** (from Windows locale), **PL**, **US**, **GB**, **DE**, **CZ**, **SK**, **HU**, and **Weekends only**.
  - Single source of truth shared across notifications, tray/status severity, and background checks.
- **Native Active Directory Read & Offline Cache**: Reads domain password metadata (`msDS-UserPasswordExpiryTimeComputed` / `pwdLastSet` / `userAccountControl`) with a 30-second timeout, in-flight deduplication, and versioned per-user offline cache when disconnected from corporate VPN.

### Modal Expiration Alert & Windows Post-Change SSO Guidance

- Dedicated **Modal Expiration Alert** window with a strict two-line countdown (remaining days + live `HH:mm:ss` timer), Weekend Guard emphasis, and 3-hour snooze (safely overridden when the scheduled daily notification time arrives).
- Built-in **Windows Post-Change Guidance** card walking users through locking and unlocking Windows (`Win+L`), reconnecting VPN, and refreshing Kerberos/SSO sessions — **without ever modifying or deleting Windows Credential Manager entries**.

### In-App Active Directory Password Change

- Change your domain password directly inside PasswordMonitor without opening Windows Security dialogs or web portals.
- Real-time advisory password strength meter and pre-flight domain controller availability check.
- Stable, non-leaking diagnostic codes (`PM-PWD-001` through `PM-PWD-010`) with policy failure breakdown (including minimum password age / recent-change context) and one-click contextual troubleshooting.

### 5-Section Settings Rail, Background Monitoring & Notifications

- Clean Windows-native **Settings** window with a left navigation rail (`General`, `Notifications`, `Directory`, `Advanced`, and `Help` with `Ctrl+1`..`Ctrl+5` and `F1` shortcuts):
  - **Progressive Disclosure**: Toggle weekend & holiday awareness with an expandable custom calendar and workday buffer section.
  - **Quiet Hours & Daily Alert Slot**: Skips overnight background noise (`18:01`–`05:59` by default) while honoring your scheduled daily alert time, plus a one-click **Test notification** action.
  - **Standard-User Background Operation**: Per-user login startup, wake/unlock refresh, single-instance foreground activation, and Delete Local Data — no administrator rights required.

### Built-in Help & Contextual Troubleshooting Center (`F1`)

- Offline **Help & Troubleshooting** center accessible from the system tray, Main Status (`F1`), Settings (`Help` section or `F1`), Password Change result banner, and About update errors.
- **17 Windows-native troubleshooting topics** covering AD/VPN connectivity, Entra-only detection, password policy errors, notifications/startup, update verification, holiday shifts, and log export.
- Priority-based contextual routing (with safe fallback to general FAQ on multi-issue ties), diacritic-insensitive multi-term search (including Polish `ł`/`Ł`), copyable safe diagnostic commands (`nltest /dsgetdc:%USERDNSDOMAIN%`, `dsregcmd /status`), and quick actions opening Windows Settings (`ms-settings:notifications`, `ms-settings:signinoptions`, `ms-settings:startupapps`).

### Diagnostic Logs, Privacy & Native WinUI 3 Design

- **Built-in Logs Window (`Ctrl+L`)**: Color-coded viewer with severity filters (`All`, `Info`, `Warning`, `Error`, `Debug`), instant search, configurable auto-refresh (`Immediate`, `1 min`, `5 min`), Show in Explorer, and sanitized Export.
- **100% Local & Zero Telemetry**: No remote analytics, crash-upload SDKs, or tracking of any kind.
- **Owner-Only NTFS ACLs & Privacy Sanitizer**: Settings, cache, and logs under `%LOCALAPPDATA%\PasswordMonitor\` are protected by owner-only Windows ACLs; passwords, Kerberos tickets, emails, usernames, and LDAP paths are never logged in plaintext.
- **Summer Night / Clear Sky / High Contrast Themes**: Native WinUI 3 interface with automated Theme Guard CI, 100–200% DPI scaling, and runtime **English / Polish** switching backed by automated Localization Guard CI.

### Cryptographically Verified Auto-Updater

- Updates distributed via GitHub Releases with strict HTTPS redirect allowlisting.
- Every package is verified against a domain-separated Ed25519-signed manifest (`PasswordMonitorForWindowsUpdateManifest/v1`), SHA-256 hash, Windows Authenticode publisher identity, and anti-downgrade rules before installation.
- Supports `normal` (subtle toast + in-app badge + 7-day Remind Later) and `critical` (high-priority blocker) urgency, with 24-hour success cooldown, 1-hour failure retry, and 2-minute in-flight deduplication.

---

## Requirements

- **Operating System**: Windows 10 (version 2004 / build 19041 or newer) or Windows 11 (`x64` or `ARM64`).
- **Account Type**: Classic Active Directory domain-joined or Hybrid Entra ID / Active Directory domain account.
  - *Cloud-only Entra ID (Azure AD) accounts and local Workgroup accounts are explicitly detected and shown as unsupported rather than failing silently.*
- **Offline / Remote Behavior**: When off corporate Wi-Fi or disconnected from VPN, PasswordMonitor continues running with cached expiration data, local logs, and offline help. Live AD reads and domain password changes require network reachability to a Domain Controller (corporate LAN/Wi-Fi or VPN).

---

## Installation

### Option 1: Quick Install via PowerShell (Recommended, No Admin Required)

Run in PowerShell to download the latest GitHub Release, verify SHA-256, install to `%LOCALAPPDATA%\Programs\PasswordMonitor`, create a Start Menu shortcut, and launch the app:

```powershell
irm https://raw.githubusercontent.com/kamilpopowicz/PasswordMonitor-for-Windows/main/scripts/install.ps1 | iex
```

### Option 2: Manual Download

1. Download `PasswordMonitorForWindows-x64.zip` and `PasswordMonitorForWindows-x64.zip.sha256` from [GitHub Releases](https://github.com/kamilpopowicz/PasswordMonitor-for-Windows/releases) (or the latest `windows-release-unsigned` artifact in [Windows Release Pipeline](https://github.com/kamilpopowicz/PasswordMonitor-for-Windows/actions/workflows/release.yml)).
2. Verify the SHA-256 hash in PowerShell:
   ```powershell
   $expected = (Get-Content .\PasswordMonitorForWindows-x64.zip.sha256).Split(' ')[0].ToLower()
   $actual = (Get-FileHash .\PasswordMonitorForWindows-x64.zip -Algorithm SHA256).Hash.ToLower()
   if ($expected -eq $actual) { "SHA-256 OK" } else { throw "SHA-256 MISMATCH" }
   ```
3. Extract `PasswordMonitorForWindows-x64.zip` to a local folder (for example `%LOCALAPPDATA%\Programs\PasswordMonitor`) and launch `PasswordMonitor.Windows.App.exe` (self-contained — no separate `.NET 10` download required).

> **Windows SmartScreen Note**: Unsigned pre-PROD builds trigger Windows SmartScreen on first launch. Click **More info** → **Run anyway** only after verifying the SHA-256 checksum. Signed `v1.0.0+` builds will ship from the isolated `release-signing` pipeline.

---

## Build from Source

### Prerequisites

- Windows 10 (19041+) or Windows 11
- [.NET 10 LTS SDK](https://dotnet.microsoft.com/) (pinned in `global.json`)
- Python 3.9+ (for Theme Guard and Localization Guard scripts)

### Commands

```powershell
# 1. Run Theme Guard and Localization Guard
python scripts/check_theme_guard.py
python scripts/check_localizations.py

# 2. Run automated unit, mocked integration, and security negative tests
dotnet test tests/PasswordMonitor.Windows.Tests/PasswordMonitor.Windows.Tests.csproj -c Release --filter "Tier=Unit|Tier=MockedIntegration|Tier=SecurityNegative"

# 3. Publish self-contained unpackaged x64 app
dotnet publish src/PasswordMonitor.Windows.App/PasswordMonitor.Windows.App.csproj -c Release -r win-x64 --self-contained true -p:Platform=x64 -p:PublishTrimmed=false -p:PublishSingleFile=false -p:PublishReadyToRun=false -o publish/win-x64
```

---

## Troubleshooting & FAQ

<details>
<summary><strong>"Domain Unavailable" (PM-PWD-003 / PM-AD-003) when checking or changing password</strong></summary>

Active Directory reads and password changes require direct reachability to a Domain Controller over corporate LAN/Wi-Fi or VPN.
- Connect to your corporate VPN and click **Check now** in the main window or system tray.
- To verify DC discovery in Command Prompt:
  ```cmd
  nltest /dsgetdc:%USERDNSDOMAIN%
  ```
</details>

<details>
<summary><strong>Account shows "Unsupported identity" or "No domain"</strong></summary>

PasswordMonitor monitors on-premises / Hybrid Active Directory passwords. Cloud-only Entra ID or local Workgroup accounts do not expose Active Directory `pwdLastSet` attributes.
- Run `dsregcmd /status` in Command Prompt to inspect `DomainJoined` vs `AzureAdJoined`.
</details>

<details>
<summary><strong>Windows or VPN still prompts for the old password after a successful change</strong></summary>

After changing your AD password inside PasswordMonitor:
1. Lock Windows (`Win+L`) and sign back in with the **new** password to update your cached logon credentials and Kerberos TGT.
2. Reconnect corporate VPN if active.
3. Open **Help (`F1`)** for the full post-change Windows SSO guide. PasswordMonitor intentionally never modifies or deletes Windows Credential Manager entries.
</details>

<details>
<summary><strong>Where are logs stored and what do diagnostic codes mean?</strong></summary>

- Local logs are stored per-user with owner-only NTFS ACLs in:
  `%LOCALAPPDATA%\PasswordMonitor\Logs\`
- Press **`Ctrl+L`** inside the app to view, filter, or export privacy-sanitized logs.
- Common stable diagnostic codes:
  - `PM-PWD-001`: Current password invalid
  - `PM-PWD-002`: New password rejected by domain complexity/history policy
  - `PM-PWD-003`: Domain controller unreachable / VPN disconnected
  - `PM-PWD-005`: Minimum password age not met (changed too recently)
  - `PM-PWD-006`: Account locked or disabled
  - `PM-AD-001` – `PM-AD-006`: AD discovery, timeout, or identity scope diagnostics
  - `PM-UPD-001` – `PM-UPD-005`: Update check, Ed25519/SHA-256 verification, downgrade, or install diagnostics
</details>

---

## Documentation Links

- [CONTRIBUTING.md](CONTRIBUTING.md) — Developer setup, Theme Guard, Localization Guard, tests, and PR guidelines
- [SECURITY.md](SECURITY.md) — Security policy, private vulnerability reporting, updater trust model, and logging rules
- [RELEASE.md](RELEASE.md) — Versioning rules, Release Please, and isolated `release-signing` pipeline
- [docs/windows-product-baseline.md](docs/windows-product-baseline.md) — Product parity baseline and milestones
- [docs/qa-matrix.md](docs/qa-matrix.md) — Windows QA & real AD lab test matrix
- [docs/password-alert-smoke-test.md](docs/password-alert-smoke-test.md) — Expiration alert, Weekend Guard, and holiday shift smoke checklist
- [docs/e2e-update-notification-flow.md](docs/e2e-update-notification-flow.md) — End-to-end updater verification checklist
- [docs/release-checklist.md](docs/release-checklist.md) — Pre-release and `v1.0.0` launch checklist
- [docs/assets/README.md](docs/assets/README.md) — Screenshot capture guide for `v1.0.0` EN/PL showcase assets
- [LICENSE](LICENSE) — MIT License details

---

## License

This project is licensed under the [MIT License](LICENSE). Copyright © Kamil Popowicz.
