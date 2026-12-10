# ADR-005: Windows Release, Pre-PROD Versioning and Cryptographic Update Contract

- **Status**: Accepted
- **Date**: 2026-12-10
- **Tracking**: #1, #15, #22

## Decision

1. **Versioning Progression**: Pre-PROD releases progress from `0.0.1` through `0.9.x` RC; `v1.0.0` is published only on full parity with macOS `v1.13.0` + 24h update check cooldown.
2. **Manifest Cryptography**: Managed RFC 8032 Ed25519 signing/verification via `BouncyCastle.Cryptography` `2.7.0`, domain-separated prefix `PasswordMonitorForWindowsUpdateManifest/v1\n`, canonical alphabetically-sorted JSON, pinned public keys indexed by `signingKeyID`, and SHA-256 payload verification.
3. **Background Check Cadence**: `DefaultSuccessCooldown = 24h`, `DefaultFailureCooldown = 1h`, `DefaultInFlightTtl = 2m`, `NormalRemindLaterInterval = 7d` (ignored by `critical` updates).
4. **Pipeline Isolation**: Build/test job has zero signing secrets; `publish` job executes exclusively inside the protected `release-signing` GitHub Environment and uploads assets with `--clobber` before flipping `--draft=false`.
