# Windows QA Matrix & AD Lab Validation Checklist

Tracking issue: #30.
Run against pre-PROD Release Candidate (`0.9.x`) on a real domain-joined Windows 11/10 machine before cutting `v1.0.0`.

## 1. Environment & Multi-User Isolation
- [ ] Standard Windows user (no local administrator rights): launch, check status, enable/disable startup, export logs, change settings.
- [ ] Single-instance check: second launch exits cleanly / activates existing instance without blocking another Windows user on the same machine.
- [ ] Verify owner-only NTFS ACLs on `%LocalAppData%\PasswordMonitor\{Cache,Logs,Settings}`.

## 2. Active Directory & Network Matrix
- [ ] Classic AD (Corporate LAN): live read of `msDS-UserPasswordExpiryTimeComputed` / `pwdLastSet` matches domain expiry date.
- [ ] Corporate VPN ON: live check succeeds; `Change password` button enabled.
- [ ] Corporate VPN OFF: falls back cleanly to `OfflineCache` with last-checked timestamp; `Change password` button disabled with clear VPN guidance.
- [ ] No cache + offline: shows `StatusVpnRequired` with next step (`Check now`).
- [ ] Non-domain local account / Entra-only account: shows `NoDomain` / `UnsupportedIdentity` rather than generic error.

## 3. UI, Themes, DPI & Accessibility (EN + PL)
- [ ] **Summer Night (Dark)**, **Clear Sky (Light)**, **Auto**, and **Windows High Contrast** across all 6 windows (Main Status, Settings 4 tabs, Logs, Modal Alert, Password Change, About).
- [ ] Display scaling at 100%, 125%, 150%, and 200% in both EN and PL — zero clipped or overlapping labels.
- [ ] Keyboard shortcuts: `Ctrl+1..4` (Settings icon-rail tabs), `Ctrl+L` (Logs).
- [ ] Weekend Guard: verify Friday 16:00 – Monday 08:00:00 expiration shows bold danger highlight and banner.
- [ ] Modal Expiration Alert (`Settings -> Notifications -> Test notification`): verify live two-line countdown (`days` + `HH:mm:ss`), `End test` closes cleanly without mutating real snooze state.

## 4. Power, Session & Background
- [ ] Sleep/wake (`WM_POWERBROADCAST`) triggers status refresh.
- [ ] Lock/unlock (`Win+L`, `WTSRegisterSessionNotification`) triggers status refresh.
- [ ] Clean Quit removes system tray icon with zero ghost icons or orphan processes.

## 5. Domain Password Change & Post-Change SSO (Controlled Test)
- [ ] Pre-flight blocks submission when offline.
- [ ] Live advisory strength meter updates while typing; mismatched confirm disables Submit.
- [ ] Controlled live password change succeeds, refreshes expiry date, keeps persistent success banner + Windows Lock/Unlock guidance visible.
- [ ] Zero occurrences of submitted passwords in active, rotated, or exported logs.
- [ ] Windows Credential Manager untouched before and after password change.

## 6. Updater & Cleanup Smoke
- [ ] Dry-run of `.github/workflows/release.yml` succeeds on `windows-latest`.
- [ ] `Delete local data` removes Cache/Logs/Settings/State and startup entry without touching Credential Manager.
