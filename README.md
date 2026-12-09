# PasswordMonitor for Windows

Native Windows application for monitoring Active Directory password expiration, avoiding weekend lockouts (**Weekend Guard**), receiving smart notifications, and changing domain passwords safely — designed for full functional parity with [PasswordMonitor for macOS](https://github.com/kamilpopowicz/PasswordMonitor) (`v1.13.0` + 24-hour background update check cooldown).

## Current Status (Pre-PROD Foundation)

This repository is currently in the pre-production planning and implementation preparation phase.

- **Pre-PROD Versioning**: Internal milestones progress from `0.0.1` (`0.0.1` -> `0.x.y`).
- **PROD Release Gate (`v1.0.0`)**: No public `v1.0.0` release is published until full parity with macOS `v1.13+`, AD lab validation (#30), security gates (#28 / #20), and public bilingual OSS documentation (#36) are complete.
- **Native Architecture**: Built from the ground up with C# / .NET LTS, WinUI 3 (Windows App SDK), and Windows-native Active Directory / LDAP / NetAPI adapters — not a direct Swift port.

## Planned Feature Parity (`v1.0.0`)

- **Expiry Monitoring & Weekend Guard**: Live countdown (`days`, `hours` < 24h, `minutes` < 1h), exact expiration date and weekday, lifetime progress bar, and bold red **Weekend Guard** highlight for expirations between Friday 16:00 and Monday 08:00.
- **Native System Tray & Single-Instance Shell**: Per-user tray icon, compact status window, and reliable foreground window activation without requiring administrator privileges.
- **Summer Night / Clear Sky Design System**: Refined dark (`Summer Night`) and light (`Clear Sky`) WinUI 3 themes, High Contrast support, 100–200% DPI compliance, automated Theme Guard CI, and runtime EN/PL localization.
- **4-Tab Icon-Rail Settings**: `General`, `Notifications`, `Directory`, and `Advanced` tabs (`Ctrl+1`..`Ctrl+4`) with read-only detected AD domain status, Quiet Hours, and Test Notification.
- **Background Monitoring, Toasts & Modal Alert**: Per-user login startup, wake/unlock refresh, Windows toast notifications with snooze & quiet hours, and a dedicated modal expiration alert window with a two-line countdown (`days` + live `HH:mm:ss`).
- **In-App Domain Password Change & Post-Change Guidance**: Real-time advisory strength meter, pre-flight DC check, stable `PM-PWD-*` diagnostic codes, persistent result panels, and verified Windows Lock/Unlock/VPN/SSO guidance (without modifying Windows Credential Manager).
- **Privacy-Safe Logs (`Ctrl+L`)**: Built-in Console-style viewer with severity filters, search, auto-refresh (`Immediate`, `1 min`, `5 min`), Show in Explorer, Export, cross-process locking, owner-only ACLs, and zero secret logging.
- **Cryptographically Verified Auto-Updater**: Signed GitHub Releases (`MSIX` / `MSIX bundle`), Ed25519 manifest verification + SHA-256 integrity, `normal` / `critical` urgency handling, and 24-hour automatic check cooldown.

## Delivery Roadmap

Full tracking lives in Epic #2 and GitHub Milestones (`M0`–`M6` -> `v1.0.0`, plus `Post-1.0 / v2.0` for Dashboard 2.0 #19):

- **M0 (`0.0.1`)**: Bootstrap, Architecture ADRs, API Map & PoC Gates (#3, #23, #24, #26, #27, #29, #32, #33)
- **M1 (`0.1.0`)**: UX Foundation, State Model, Summer Night / Clear Sky Theme, EN/PL Localization (#16, #17, #25, #31, #34)
- **M2 (`0.2.0`)**: Core Status Vertical Slice — Expiration Math, AD Read, Offline Cache, Tray Shell, Logs (#4, #5, #6, #7, #14)
- **M3 (`0.3.0`)**: Icon-Rail Settings, Background Startup/Wake, Notifications, Modal Expiration Alert, About (#8, #9, #10, #18, #35)
- **M4 (`0.4.0`)**: Password Strength, Domain Password Change (`PM-PWD-*`), Post-Change Windows SSO Guidance (#11, #12, #13)
- **M5 (`0.5.0`)**: Release Contract, 24h Cooldown Ed25519/SHA256 Updater, MSIX/Installer, Release Please CI (#1, #15, #21, #22)
- **M6 (`0.9.x` -> `1.0.0`)**: Threat Model, Security Gates, Full Windows QA Matrix & AD Lab, Bilingual Public Docs & `v1.0.0` PROD (#2, #20, #28, #30, #36)

## Documentation

- [docs/windows-product-baseline.md](docs/windows-product-baseline.md) — Product parity contract, milestones, and non-goals
- [CONTRIBUTING.md](CONTRIBUTING.md) — Developer requirements, Conventional Commits, Theme/Localization guards, and security rules
- [SECURITY.md](SECURITY.md) — Security policy, vulnerability reporting, updater trust model, and logging classification
- [RELEASE.md](RELEASE.md) — Pre-PROD (`0.0.1+`) to PROD (`1.0.0`) versioning, Release Please, and signing pipeline
- [LICENSE](LICENSE) — MIT License

> Full public bilingual documentation (`README.md` + `README.pl.md`) with live Windows screenshots and final installation instructions will be completed in #36 prior to the `v1.0.0` release.
