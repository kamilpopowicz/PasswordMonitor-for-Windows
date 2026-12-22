# Public Screenshot Assets Guide (EN & PL)

Before tagging `v1.0.0` PROD, capture real Windows 11 screenshots (100% or 150% DPI) using redacted/demo domain data only (`CONTOSO`, `j.doe`) — **never corporate domains, real usernames, or internal hostnames**.

## Required Files

Place English screenshots in `docs/assets/en/` and Polish screenshots in `docs/assets/pl/`:

1. `status-showcase.png` — Main Status window (Summer Night dark + Clear Sky light, including Weekend Guard highlight).
2. `alert-sso-showcase.png` — Modal Expiration Alert (`HH:mm:ss` countdown) with Windows Post-Change SSO Guidance card.
3. `password-change-showcase.png` — In-app Domain Password Change dialog with live strength meter.
4. `settings-showcase.png` — Settings window showing the 5-section left rail (including Help `?`), Notifications, and expanded Holiday/Buffer settings.
5. `logs-help-showcase.png` — Diagnostic Logs (`Ctrl+L`) and Help & Troubleshooting Center (`F1`).

## Hygiene Check Before Commit

- Inspect every PNG at 100% zoom to verify zero PII, internal domain names, or corporate network names.
- Verify image paths render cleanly in both `README.md` and `README.pl.md`.
