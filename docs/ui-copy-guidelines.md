# UI Copy Guidelines and Localization Acceptance

Tracking issue: #31.

## Separation of Concerns

- `PasswordMonitor.Windows.Core` and `PasswordMonitor.Windows.Platform` **never** contain user-facing UI sentences. They return semantic state enums (`AppStatusKind`, `PasswordStatusSeverity`, `DirectoryFailureReason`) and stable diagnostic codes (`PM-AD-*`, `PM-PWD-*`, `PM-UPD-*`, `PM-IPC-*`).
- `PasswordMonitor.Windows.App` owns all user-facing EN (`en-US`) and PL (`pl-PL`) copy in `Strings/{locale}/Resources.resw`.

## Tone and Terminology

- **Windows-native vocabulary**: use `System tray`, `Windows Explorer`, `Windows sign-in / lock screen`, `Windows Credential Manager`. Never leak macOS terms (`Keychain`, `Finder`, `Menu bar`, `Dock`, `LaunchAgent`).
- **Action-first errors**: primary UI explains the user action (e.g., "Connect to your corporate network or VPN, then click Check now"), avoiding raw `LDAP`, `NetAPI`, or `DsGetDcName` jargon.
- **Technical diagnostics belong in Logs/About**: stable codes (`PM-AD-003`, `PM-PWD-002`) appear in diagnostic panels and logs so support can triage without exposing secrets.
- **Update check cadence copy**: automatic background checks run at most once every **24 hours** (`at most once every 24 hours` / `najwyżej raz na 24 godziny`).
- **Polish grammar**: always format counts through `PolishPluralFormatter` (`1 dzień`, `2 dni`, `5 dni`, `12 dni`, `22 dni`) and verify longer Polish labels fit at 100–200% DPI without clipping.

## CI Acceptance

- `scripts/check_localizations.py` fails CI on missing EN/PL keys, empty values, or placeholder (`{0}`, `{1}`) mismatches.
