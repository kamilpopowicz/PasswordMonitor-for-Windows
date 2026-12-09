# macOS API to Windows API Migration Map

Reference macOS baseline: [PasswordMonitor](https://github.com/kamilpopowicz/PasswordMonitor) `v1.13.0` + `feat/daily-update-check-cooldown` (24-hour background update check cooldown).
Tracking issue: #33.

| macOS (`v1.13.0`+) Dependency / Feature | Role on macOS | Windows-Native Direction | Owner Issue |
| --- | --- | --- | --- |
| SwiftUI / AppKit | UI, windows, panels, modal alert | WinUI 3 + Windows App SDK 1.8; isolated Win32 interop where needed | #4, #17, #35 |
| `MenuBarExtra` popover | Quick status & actions | System tray icon + native WinUI 3 status window | #4, #34 |
| `PMTheme` (Summer Night / Clear Sky) + `check_theme_guard.py` | Visual system & token enforcement | WinUI 3 `ResourceDictionary` (Summer Night / Clear Sky / High Contrast) + XAML Theme Guard CI | #17 |
| Icon-rail `SettingsView` (4 tabs, `Cmd+1..4`) | Preferences UI | WinUI 3 icon-rail Settings (`General`, `Notifications`, `Directory`, `Advanced`; `Ctrl+1..4`) | #10 |
| `PasswordExpirationMath` + Weekend Guard | Expiry countdown, severity, Fri 16:00–Mon 08:00 guard | Pure C# `PasswordExpirationMath` in `Core` with `TimeProvider` | #5 |
| `PasswordExpirationAlert` (2-line countdown) | Dedicated modal expiry alert | WinUI 3 `ExpirationAlertWindow` + Weekend Guard + Windows post-change guidance card | #35 |
| `SMAppService` (`PasswordMonitorHelperApp`) | Background login agent | MSIX `StartupTask` or per-user Task Scheduler + single background scheduler | #9, #26 |
| `DistributedNotificationCenter` | App <-> helper sync | Same-user Named Pipe (current user SID ACL) or single-process tray host | #9, #26 |
| `NSWorkspace` wake notification | Resume refresh | `WM_POWERBROADCAST` + `WTSRegisterSessionNotification` (wake + unlock) | #9 |
| `UserNotifications` | System alerts & update banners | Windows App Notifications (`AppNotificationManager` toasts, running + cold launch) | #8, #26 |
| `dscl` / `SMBPasswordLastSet` | AD password age read | `System.DirectoryServices.Protocols` (`pwdLastSet`, `msDS-UserPasswordExpiryTimeComputed`, `userAccountControl`) + `NetGetJoinInformation`/`DsGetDcName` | #6, #26, #27 |
| `OpenDirectory` password change | In-app AD password change | `NetUserChangePassword` / LDAPS Password Modify (`ADR-006`) + `PM-PWD-*` codes | #11, #26 |
| macOS `login.keychain-db` sync (`PM-KCH-*`) | Post-change local keychain sync | **No automatic Credential Manager mutation**; verified Windows Lock/Unlock/VPN/SSO user guidance | #12 |
| `UserDefaults` / shared suite | Settings & state persistence | Per-user JSON / MSIX `LocalSettings` + owner-only Windows ACLs | #7, #10 |
| Owner-only logs (`0600`) + Finder reveal | Privacy-safe diagnostics | Per-user file logger + cross-process mutex + owner-only ACL + `Show in Explorer` (`Ctrl+L`) | #14 |
| `Localizable.xcstrings` + `check_localizations.py` | EN/PL localization + CI guard | `.resw` resources + Polish plural formatter + CI Localization Guard (AI Language Assist out of scope) | #16, #31 |
| Ed25519 + SHA-256 updater (`24h` cooldown, `normal`/`critical`) | Verified direct GitHub Releases updater | Signed MSIX/bundle + Ed25519 manifest (`PasswordMonitorForWindowsUpdateManifest/v1`) + `24h` cooldown + `PackageManager` | #1, #15, #21 |
| `Release Please` + `Version.xcconfig` + `pr-title-guard` | Automated SemVer & CI | `Release Please` + `Directory.Build.props` (`0.0.1` -> `1.0.0`) + `windows-latest` CI | #1, #22 |

## Explicitly Non-Equivalent Behaviors

1. **macOS Keychain vs Windows Credential Manager**: macOS requires synchronizing `login.keychain-db` after an AD password change. On Windows, PasswordMonitor **never** modifies or deletes Windows Credential Manager entries (#12, #21); instead it provides verified post-change guidance (Lock/Unlock `Win+L`, VPN reconnect, Kerberos/SSO).
2. **macOS Menu Bar vs Windows System Tray**: Windows uses tray icon + native WinUI 3 windows rather than mimicking macOS menu-bar popover geometry (#4, #34).
3. **Apple Intelligence Language Assist**: macOS-specific (`FoundationModels`) and out of scope for Windows `v1.0.0` (#16, #24).
