# Testing Strategy and Test Tiers

Tracking issue: #29.

## 7-Tier Test Model

Every implementation issue declares the test tiers required before close:

| Tier | xUnit Trait / Runner | Where It Runs | Scope |
| --- | --- | --- | --- |
| **1. Unit** | `[Trait("Tier", "Unit")]` | PR CI (`windows-latest`) | Pure `Core` logic: expiration math, Weekend Guard, FILETIME, state reducer, settings validation, notification/snooze/quiet-hours engine, password strength, `PM-PWD-*` mapping, PII log sanitization, SemVer/Ed25519/manifest verifier, Polish plurals. |
| **2. Mocked Integration** | `[Trait("Tier", "MockedIntegration")]` | PR CI (`windows-latest`) | Fake AD provider, fake `TimeProvider`, fake update client, fake toast activation, fake IPC — full state transitions and error recovery without external dependencies. |
| **3. Static Guards** | `scripts/check_theme_guard.py`, `scripts/check_localizations.py`, `pr-title-guard.yml` | PR CI (`windows-latest` & `ubuntu-latest`) | Zero hardcoded XAML style tokens, 100% EN/PL key & placeholder parity, Conventional Commits PR titles. |
| **4. Security Negative** | `[Trait("Tier", "SecurityNegative")]` | PR CI + Windows lab | Forbidden log fields never emitted, tampered manifest/asset/downgrade/untrusted redirect rejected, path traversal blocked, per-user ACL enforced, cross-user IPC denied, zero Credential Manager mutation. |
| **5. Windows Integration** | `[Trait("Tier", "WindowsIntegration")]` | Windows dev/lab machine | Single instance across users, tray lifecycle, cold/warm toast activation, `StartupTask`/Task Scheduler, wake/unlock triggers, Show in Explorer, cross-process log file locking. |
| **6. AD Lab** | Manual / Lab checklist (`#30`) | Domain-joined Windows machine | Real `pwdLastSet` & `msDS-UserPasswordExpiryTimeComputed`, VPN on/off, controlled domain password change (`PM-PWD-*`), post-change Lock/Unlock/VPN/SSO verification, standard user without local admin. |
| **7. Manual UX & Release Smoke** | Release checklist (`#30`) | Clean Windows 11/10 VM | EN/PL wrapping, Summer Night / Clear Sky / High Contrast, 100–200% DPI, keyboard-only & Narrator audit, clean install, signed upgrade, uninstall, Delete Local Data, zero leftover tasks/processes. |

## PR CI Command Reference

```powershell
# Automated tiers executed on every non-draft PR
dotnet test tests/PasswordMonitor.Windows.Tests/PasswordMonitor.Windows.Tests.csproj `
  -c Release `
  --filter "Tier=Unit|Tier=MockedIntegration|Tier=SecurityNegative"
```
