# Security Baseline

PasswordMonitor for Windows handles corporate identity and password-related
state. Security decisions must be made before implementation, not after the UI
is complete.

## Required Security Properties

- Per-user app data, logs, cache, IPC, and startup registration.
- No password values in logs, telemetry, crash dumps, command-line arguments,
  settings, cache, update metadata, or issue reports.
- Code signing and trusted publisher identity before release.
- Same-user IPC only.
- Signed update metadata and verified payload integrity.
- No destructive Credential Manager operations without an explicit design and
  security review.

## High-Risk Areas

- Active Directory reads.
- Domain password change.
- Windows credential and SSO behavior after password change.
- IPC between UI and any background worker.
- Installer, updater, and startup registration.
- Logs and diagnostics.

Each high-risk area requires a threat-model note, tests, and review before it
can be considered release-ready.
