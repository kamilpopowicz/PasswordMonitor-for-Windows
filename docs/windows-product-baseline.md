# Windows Product Baseline

Reference macOS baseline: [PasswordMonitor](https://github.com/kamilpopowicz/PasswordMonitor) `v1.13.0` + `feat/daily-update-check-cooldown` (24-hour background update check cooldown) + `feature/workday-holiday-alerts` (offline workday & holiday warning shift) + `feature/issue-21-faq-troubleshooting` (in-app FAQ & contextual troubleshooting).

## Versioning & Release Strategy

- **Pre-PROD (`0.0.1` – `0.9.x`)**: Every development milestone before full parity increments from `0.0.1`.
- **PROD (`1.0.0`)**: Full functional, UX, and security parity with the macOS baseline is the gate for `v1.0.0`.
- **Post-1.0 (`2.0.0`)**: Full modular Dashboard 2.0 UI and future employee self-service modules (HR Portal, Network Drives) live in `Post-1.0 / v2.0` (#19).

## Unified Milestone Progression (Aligned with Epic #2 & #23)

1. **M0 (`v0.0.1`) — Bootstrap, Architecture & PoC Gates**
   - Solution scaffold (`PasswordMonitor.Windows.sln`, `Core` / `Platform` / `App` / `Tests`), `Directory.Build.props` at `0.0.1`, ADRs, macOS -> Windows API map (#33), 7-tier test strategy (#29), DoR/DoD (#32), identity scope (#27), and 6 technical PoC gates (#26).
2. **M1 (`v0.1.0`) — UX Foundation & Design System**
   - Windows UX architecture (#34), semantic UX state model (#25), UI copy guidelines (#31), refined **Summer Night (dark) / Clear Sky (light)** theme tokens + High Contrast + Theme Guard CI (#17), and EN/PL localization + Localization Guard CI (#16).
3. **M2 (`v0.2.0`) — Core Status Vertical Slice**
   - Pure C# expiration math + **Weekend Guard** (Fri 16:00 – Mon 08:00:00) + offline **Workday & Holiday Warning Shift** (`HolidayCalendarProvider` for PL/US/GB/DE/CZ/SK/HU/Auto/WeekendsOnly + `EffectiveWarningThreshold` with 0–5 workday buffer) + `remainingProgress` + `days`/`hours`/`minutes` + `PasswordStatusSeverity` (#5).
   - Native Windows AD `pwdLastSet` / `msDS-UserPasswordExpiryTimeComputed` / `userAccountControl` read with 30s timeout and in-flight deduplication (#6).
   - Versioned per-user offline cache with owner-only ACLs (#7).
   - WinUI 3 shell, system tray icon, per-user single instance, foreground activation (#4).
   - Console-style privacy-safe Logs window (`Ctrl+L`, severity filters, search, auto-refresh, cross-process lock, owner-only ACLs, no stdout in Release) (#14).
4. **M3 (`v0.3.0`) — Background, Notifications, Modal Alert & Settings**
   - Typed settings service and **4-tab icon-rail Settings UI** (`General`, `Notifications`, `Directory`, `Advanced`, `Ctrl+1..4`) (#10).
   - Per-user login startup, wake/unlock handling, and single-owner background scheduler without admin rights (#9).
   - Windows App Notifications (toasts), 3h snooze, Quiet Hours (`18:01`–`05:59`), `checkNow` vs `scheduledTime` semantics, and duplicate suppression (#8).
   - Dedicated **Modal Expiration Alert Window** with strict two-line countdown (`days` + live `HH:mm:ss`), Weekend Guard highlight, and Windows post-change guidance card (#35).
   - About window, single centralized update status panel, subtle in-app update badges (#18), and dedicated Windows-native **Help & Troubleshooting Center** (`F1`, tray, main status, password change banner, about update error) with 17 offline FAQ topics, diacritic-insensitive EN/PL search, copyable safe diagnostic commands (`nltest`, `dsregcmd`), and deep links to Windows Settings (`ms-settings:*`).
5. **M4 (`v0.4.0`) — Domain Password Change & Post-Change SSO Guidance**
   - Advisory password strength analyzer (#13).
   - In-app domain password change with pre-flight DC check, `PM-PWD-001`..`PM-PWD-010` diagnostic codes, policy failure breakdown (including recent-change context), and persistent result panels (#11).
   - Lab-verified Windows post-change guidance (Lock/Unlock, VPN, Kerberos/SSO) with zero Credential Manager mutation (#12).
6. **M5 (`v0.5.0`) — Update Pipeline, Installer & CI Automation**
   - Release contract (#1), Release Please + Conventional Commits + `PR Title Guard` + `PR Tests` + isolated `release-signing` pipeline (#22).
   - Cryptographically verified updater (Ed25519 signed manifest + SHA-256 + Authenticode publisher/identity, **24h success cooldown**, 1h failure retry, 2m in-flight TTL, 7d normal remind-later, `normal` vs `critical` blocker) (#15).
   - MSIX/installer install, signed upgrade, clean uninstall, and in-app Delete Local Data (#21).
7. **M6 (`v0.9.x` -> `v1.0.0` PROD) — Hardening, QA Matrix & OSS Docs**
   - Threat model & 6 security gates sign-off (#20, #28).
   - Full Windows QA matrix & real AD lab validation (#30).
   - Bilingual public OSS documentation (`README.md`, `README.pl.md`), EN/PL screenshots, templates, and release polish (#36).

## Explicit Non-Goals for `v1.0.0`

- Entra-only (cloud-only) account support (must display explicit `UnsupportedIdentity` state).
- Full Dashboard 2.0 UI, HR Portal, and Network Drives integrations (deferred to `Post-1.0 / v2.0`).
- Apple-only on-device AI Language Assist.
- Automatic modification or deletion of Windows Credential Manager entries.
- Interactive `LocalSystem` Windows Services.
- Remote analytics, tracking, or telemetry of any kind.
