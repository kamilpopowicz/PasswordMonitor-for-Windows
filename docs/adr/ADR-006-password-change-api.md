# ADR-006: Windows Domain Password Change API and Secret Handling

- **Status**: Accepted (pending AD lab verification in #30)
- **Date**: 2026-12-10
- **Tracking**: #11, #12, #28

## Decision

1. **Primary API**: `NetUserChangePassword` (`netapi32.dll`) targeting the discovered Active Directory domain DNS name (`DsGetDcName`).
2. **Secret Lifetime & Hygiene**:
   - Inputs are collected in WinUI `PasswordBox` controls, passed as `char[]` buffers, and zeroed via `Array.Clear` in `finally`.
   - Passwords are never written to logs, exceptions, command-line arguments, environment variables, settings, cache, or IPC pipes.
   - All failures map to stable diagnostic codes (`PM-PWD-001`..`PM-PWD-010`) with persistent success/error result panels.
3. **Post-Change Posture**: PasswordMonitor never modifies Windows Credential Manager (#12).
