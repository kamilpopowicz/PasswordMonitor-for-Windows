# ADR-003: Pre-PROD Versioning (`0.0.1` -> `1.0.0`) and Packaging Progression

- **Status**: Accepted
- **Date**: 2026-12-09
- **Tracking**: #1, #3, #21, #22, #23

## Context

Windows implementation progresses iteratively across milestones `M0`–`M6`. Version numbers must clearly distinguish pre-production builds from the first production release.

## Decision

1. **Single Version Source of Truth**: `Directory.Build.props` defines `<Version>` (annotated with `x-release-please-start-version` / `x-release-please-end` for Release Please), deriving `<AssemblyVersion>` and `<FileVersion>` (`$(Version).0`).
2. **Pre-PROD Progression (`0.0.1` – `0.9.x`)**:
   - `M0`: `0.0.1`
   - `M1`: `0.1.0`
   - `M2`: `0.2.0`
   - `M3`: `0.3.0`
   - `M4`: `0.4.0`
   - `M5`: `0.5.0`
   - `M6 RC`: `0.9.x`
3. **PROD Release Gate (`1.0.0`)**:
   - `v1.0.0` is cut ONLY after full functional, UX, and security parity with macOS `v1.13.0` (+ 24h update check cooldown) is verified across the Windows QA matrix, AD lab (#30), security gates (#20, #28), and public bilingual OSS documentation (#36).
4. **Packaging Progression**:
   - Developer/PR CI builds default to `<WindowsPackageType>None</WindowsPackageType>` with `WindowsAppSDKSelfContained=true` so every PR validates full WinUI 3 / XAML compilation without requiring code-signing secrets.
   - MSIX / MSIX bundle packaging (`Package.appxmanifest`, `/p:WindowsPackageType=MSIX`) is validated in PoC-6 (#26) and finalized in M5 (#1, #21, #22) with isolated signing in the protected `release-signing` GitHub Environment.

## Consequences

- `AppMetadata.DetermineChannel()` classifies `0.x.y` and `-rc` builds as `PreProduction` and `>= 1.0.0` stable SemVer tags as `Stable`.
- Release Please can automate version bumps cleanly from `0.0.1` through `1.0.0` without manual multi-file edits.
