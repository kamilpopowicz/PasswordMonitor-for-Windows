# E2E Update & Notification Flow Verification

Verification checklist for the cryptographically verified updater and notification scheduler on Windows.

## 1. Automated Security Negative Verification (CI / Local)

Run before any manual E2E testing:

```powershell
dotnet test tests/PasswordMonitor.Windows.Tests/PasswordMonitor.Windows.Tests.csproj -c Release --filter "Tier=SecurityNegative"
```

Confirm coverage passes for:
- Forged or invalid Ed25519 manifest signatures (`PM-UPD-002`)
- SHA-256 checksum mismatch (`PM-UPD-003`)
- Downgrade rejection (`PM-UPD-004`)
- Non-HTTPS or non-allowlisted redirect rejection
- Same-user ACL and privacy sanitizer enforcement

## 2. Manual Windows E2E Flow

1. **Scheduled Check & 24h Cooldown**
   - Launch PasswordMonitor and trigger **Check for updates** in **About**.
   - Verify the update state displays **Up to date** (or available release details) and records the 24-hour success cooldown without spamming repeated checks on window focus.
2. **Failure Retry & Contextual Help**
   - Disconnect from the internet / block `api.github.com` and trigger **Check for updates**.
   - Confirm About displays the error banner (`PM-UPD-001`) and clicking **Help** routes directly to the network/proxy update troubleshooting article.
3. **Normal vs Critical Urgency**
   - Verify `normal` updates show a non-blocking banner/badge and honor 7-day **Remind later**.
   - Verify `critical` updates pause password-expiration alerts until update completion while keeping Update, Retry, Logs, About, and Quit accessible.
4. **Signed Manifest Verification (`ManifestSigner`)**
   - Verify `tools/ManifestSigner` produces a canonical domain-separated manifest (`PasswordMonitorForWindowsUpdateManifest/v1`) matching the zipped/MSIX artifact SHA-256.
