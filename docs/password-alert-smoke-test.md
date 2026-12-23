# Password Alert, Weekend Guard & Holiday Shift Smoke Test

Run this manual smoke test on a physical Windows 10/11 machine before cutting a release candidate or `v1.0.0`.

## Prerequisites

- Extract `PasswordMonitorForWindows-x64.zip` after verifying its SHA-256 hash.
- Launch `PasswordMonitor.Windows.App.exe` as a standard (non-admin) domain user.

## Smoke Steps

1. **System Tray & Single Instance**
   - Verify the tray icon appears and opens the Main Status window.
   - Launch `PasswordMonitor.Windows.App.exe` a second time and verify the existing window comes to the foreground instead of spawning a duplicate instance.
2. **Modal Expiration Alert (`Test notification`)**
   - Open **Settings (`Ctrl+2` → Notifications)** and click **Test notification**.
   - Verify the **Modal Expiration Alert** opens with:
     - Two-line countdown (`days` + live `HH:mm:ss` timer ticking every second).
     - Weekend Guard bold red highlight when applicable.
     - 3-hour Snooze action and Change Password action.
     - Built-in **Windows Post-Change SSO Guidance** card.
3. **Offline Holiday & Weekend Shift**
   - In **Settings → Notifications**, confirm **Account for weekends and holidays** is enabled by default.
   - Expand **Custom holiday and buffer settings**:
     - Verify `Auto (<REGION>)`, `PL`, `US`, `GB`, `DE`, `CZ`, `SK`, `HU`, and `Weekends only` are listed.
     - Change extra workday buffer (`0`–`5`), save, restart the app, and confirm persistence.
     - Click **Reset defaults** in **Advanced** and verify reset back to enabled, `Auto`, buffer `1`.
4. **In-App Help & Troubleshooting (`F1`)**
   - Press `F1` from Main Status and click **Help** (question mark section) in Settings (`Ctrl+5`).
   - Search with Polish without diacritics (e.g. `swieta haslo`) and verify matching results.
   - Copy `nltest /dsgetdc:%USERDNSDOMAIN%` to clipboard and verify quick actions open Windows Settings (`ms-settings:*`).
5. **Logs Privacy Check (`Ctrl+L`)**
   - Open Logs (`Ctrl+L`), verify no plaintext passwords, emails, or unmasked corporate usernames appear, and verify **Show in Explorer** opens `%LOCALAPPDATA%\PasswordMonitor\Logs\`.
