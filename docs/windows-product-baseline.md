# Windows Product Baseline

The first Windows implementation should start as a small, testable vertical
slice:

1. Native Windows app shell with tray entry and single-instance behavior.
2. Manual password status check for the current domain user.
3. AD `pwdLastSet` read through a Windows-native adapter.
4. Expiration math and status model.
5. Per-user offline cache.
6. Basic logs without secrets.

Full parity with macOS requires additional phases:

- Background checks and notifications.
- Snooze and quiet hours.
- Password change.
- Update pipeline.
- Installer/uninstaller.
- Dashboard and future modules.

## Non-Goals For First MVP

- Entra-only support.
- HR Portal and Network Drives integrations.
- AI-assisted localization.
- Credential Manager modification.
- Custom updater before release/distribution architecture is accepted.
- Full password change before AD lab validation.
