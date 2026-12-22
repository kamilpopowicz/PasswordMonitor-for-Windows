# Release Checklist (Pre-PROD -> `v1.0.0` PROD)

## Pre-Release Verification

- [ ] All PRs targeting `main` follow Conventional Commits and pass `PR Title Guard` + `PR Tests` on `windows-latest`.
- [ ] `scripts/check_theme_guard.py` and `scripts/check_localizations.py` pass with zero violations.
- [ ] `Directory.Build.props`, `.release-please-manifest.json`, and `changelog.md` agree on the target version.
- [ ] Dry-run `Windows Release Pipeline` (`release.yml`, `dry_run=true`) succeeds on `main` and produces `PasswordMonitorForWindows-x64.zip` + `.sha256`.

## `v1.0.0` PROD Launch Gate

- [ ] Real Windows 10/11 + Active Directory lab sign-off completed per [docs/qa-matrix.md](qa-matrix.md) (#30).
- [ ] Password alert, Weekend Guard, holiday shift, and FAQ smoke test passed per [docs/password-alert-smoke-test.md](password-alert-smoke-test.md).
- [ ] Security gates and threat model reviewed per [docs/security-gates.md](security-gates.md) and [docs/security-threat-model.md](security-threat-model.md) (#20, #28).
- [ ] Protected `release-signing` GitHub Environment configured with `UPDATE_MANIFEST_PRIVATE_KEY_BASE64` and Windows code-signing certificate (#22).
- [ ] Real EN and PL screenshots captured with demo/redacted domain data per [docs/assets/README.md](assets/README.md) and embedded in `README.md` / `README.pl.md` (#36).
- [ ] Remove pre-PROD warning banner from `README.md` and `README.pl.md` in the final `v1.0.0` PR.
- [ ] Merge Release Please PR and execute `release.yml` (`dry_run=false`) after `release-signing` approval.
- [ ] Smoke-test downloaded public GitHub Release artifact on a clean Windows machine.
