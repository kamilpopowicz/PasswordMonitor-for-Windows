# Windows Identity Scope (AD, Hybrid, Entra ID, Local)

Tracking issue: #27.

## Support Matrix for `v1.0.0`

| Identity Mode | Detection Signal | Live Expiry Read | In-App Password Change | UX Behavior in `v1.0.0` |
| --- | --- | --- | --- | --- |
| **Classic AD domain-joined (Corporate LAN)** | `NetGetJoinInformation` == `NetSetupDomainName`, DC reachable via `DsGetDcName` | Supported (`msDS-UserPasswordExpiryTimeComputed` / `pwdLastSet`) | Supported (#11) | Full parity (`Healthy`/`Warning`/`Critical`/`Expired` + Weekend Guard) |
| **Classic AD over Corporate VPN** | Domain-joined; DC reachable only when VPN active | Supported when VPN up; offline cache when VPN down | Enabled only after live DC confirmation | `OfflineCache` with last-fetch timestamp & VPN prompt when offline |
| **Hybrid Entra + AD joined** | Domain-joined + Entra PRT (`NetGetAadJoinInformation`) | Supported when on-prem DC reachable (verified in PoC-3 #26) | Supported against on-prem AD DC when reachable; document writeback/sync caveats | Same as Classic AD with documented hybrid caveats |
| **Entra ID (Cloud-only) joined** | Not classic AD joined + Entra joined | **Out of scope for `v1.0.0`** | **Out of scope for `v1.0.0`** | Explicit `UnsupportedIdentity` semantic state (#25) — never a generic AD failure |
| **Local Workgroup Account (No domain)** | `NetSetupWorkgroupName` / local SID | **Out of scope** | **Out of scope** | Explicit `NoDomain` semantic state (#25) |

## Special Active Directory Account Flags

- `userAccountControl` bit `0x10000` (`DONT_EXPIRE_PASSWORD`): surfaced explicitly as `PasswordNeverExpires` rather than an error or bogus countdown.
- `pwdLastSet == 0`: surfaced explicitly as `MustChangeAtNextLogon` rather than year-1601 dates.
- Fine-Grained Password Policy (FGPP / PSO): prefer AD-computed `msDS-UserPasswordExpiryTimeComputed` (populated by the DC with FGPP applied) over manual `pwdLastSet + maxPasswordAge` whenever available, falling back to `pwdLastSet + configured maxPasswordAge` if absent.
