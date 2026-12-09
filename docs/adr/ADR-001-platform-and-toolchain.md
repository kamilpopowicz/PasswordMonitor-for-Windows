# ADR-001: Target Platform, Runtime and UI Toolchain

- **Status**: Accepted
- **Date**: 2026-12-09
- **Tracking**: #3, #26

## Context

PasswordMonitor for Windows requires a native desktop architecture with reliable Windows 10/11 integration (system tray, Windows App Notifications, Active Directory LDAP/NetAPI, per-user ACLs, High Contrast, 100–200% DPI scaling, and MSIX packaging).

## Decision

1. **Runtime & Language**: C# on **.NET 10 LTS** (`net10.0` for OS-agnostic layers; `net10.0-windows10.0.19041.0` for Windows-specific layers).
2. **UI Framework**: **WinUI 3** via **Windows App SDK 1.8** (`Microsoft.WindowsAppSDK` `1.8.260921001` + `Microsoft.Windows.SDK.BuildTools` `10.0.26100.4948`).
3. **Minimum Supported Windows Version**: Windows 10 build `19041` (2004) and Windows 11 (current supported builds).
4. **Architectures**: `x64` primary target; `ARM64` project configuration maintained alongside `x64`.
5. **CI Runner**: GitHub Actions `windows-latest` with `actions/setup-dotnet@v4` (`10.0.x`).

## Consequences

- `PasswordMonitor.Windows.Core` and `PasswordMonitor.Windows.Tests` remain 100% OS-independent and fast to test.
- WinUI 3 XAML and Windows platform layers compile and verify on `windows-latest` in every PR via `.github/workflows/pr-tests.yml`.
- Any Win32/tray interop (`NotifyIcon`, `WM_POWERBROADCAST`, `WTSRegisterSessionNotification`, `NetAPI32`) is isolated behind interfaces in `PasswordMonitor.Windows.Platform`.
