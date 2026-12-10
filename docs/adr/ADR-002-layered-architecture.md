# ADR-002: Layered Solution Architecture and Dependency Boundaries

- **Status**: Accepted
- **Date**: 2026-12-09
- **Tracking**: #3, #19, #25

## Context

To achieve full parity with macOS `PasswordMonitor v1.13.0` (+ 24h update cooldown) while keeping domain logic deterministically testable without a live AD domain controller or WinUI runtime, clear dependency boundaries are required from `v0.0.1`.

## Decision

The solution `PasswordMonitor.Windows.sln` is split into four projects with strict unidirectional dependencies:

1. `src/PasswordMonitor.Windows.Core` (`net10.0`):
   - Pure domain models, expiration math & Weekend Guard, semantic UX state reducer, notification/snooze/quiet-hours decision engine, password strength analyzer, diagnostic codes, log sanitizer, update policy (24h cooldown) & Ed25519 manifest verifier.
   - **Zero** references to WinUI, Windows App SDK, Win32 P/Invoke, LDAP, or filesystem APIs.
   - **Zero** user-facing UI prose (returns semantic enums and `PM-*` diagnostic codes only).
   - Uses .NET `TimeProvider` for deterministic clock injection.
2. `src/PasswordMonitor.Windows.Platform` (`net10.0-windows10.0.19041.0`):
   - Implements `Core` interfaces using Windows-native APIs: `System.DirectoryServices.Protocols`, `NetAPI32` (`NetGetJoinInformation`, `DsGetDcName`, `NetUserChangePassword`), per-user Windows ACLs, atomic file stores, cross-process log locks, `StartupTask`/Task Scheduler, same-user Named Pipes, Windows App Notifications, and MSIX/Authenticode verification.
3. `src/PasswordMonitor.Windows.App` (`net10.0-windows10.0.19041.0`, `UseWinUI=true`):
   - Composition root (DI), WinUI 3 windows (Main Status, Modal Expiration Alert, 4-tab Icon-Rail Settings, Password Change, Logs, About), tray shell, Summer Night / Clear Sky / High Contrast `ResourceDictionary` tokens, and EN/PL `.resw` resources.
4. `tests/PasswordMonitor.Windows.Tests` (`net10.0`, xUnit):
   - Unit, Mocked Integration, and Security Negative suites running on every PR via `dotnet test`.

## Consequences

- `Core` remains ready for future modularization (`Dashboard 2.0` in `Post-1.0 / v2.0`, #19) without coupling password domain logic to WinUI windows.
- `CoreBootstrapTests` asserts at test time that `Core` never accidentally takes a reference to `Microsoft.WinUI` or `Microsoft.WindowsAppSDK`.
