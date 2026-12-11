# Windows Post-Password-Change Credential and SSO Behavior

Tracking issue: #12.

## Default Non-Destructive Policy

PasswordMonitor for Windows **never** deletes, resets, or modifies entries in Windows Credential Manager and does not claim macOS `login.keychain-db` automatic sync semantics.

## Expected Windows Behavior After Domain Password Change

1. **Cached Domain Logon Credentials**: Windows updates local cached credentials when the user locks the workstation (`Win+L`) and unlocks it with the new password while connected to the corporate network or VPN.
2. **Kerberos Tickets & SMB Shares**: Existing Kerberos TGTs remain valid until renewal or lock/unlock; mapped drives or intranet sites may prompt once until session credentials refresh.
3. **VPN Clients & 802.1X Wi-Fi**: Corporate VPN clients that store user passwords may prompt for re-authentication on next reconnect.
4. **Browser / Microsoft 365 SSO**: Primary Refresh Token (PRT) / SSO sessions refresh automatically after Windows unlock or prompt for sign-in once.

## Lab Verification Checklist (Run on Real Domain Account in #30)

- [ ] Change domain password via in-app dialog (#11) while on corporate LAN/VPN.
- [ ] Lock (`Win+L`) and unlock with the new password; verify cached logon succeeds.
- [ ] Access an AD-authenticated SMB share or intranet service.
- [ ] Reconnect corporate VPN and confirm expected behavior.
- [ ] Inspect Windows Credential Manager before and after to verify zero unintended deletions or modifications.
