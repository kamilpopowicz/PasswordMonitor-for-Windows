# Windows Product UX Principles and Information Architecture

Tracking issue: #34.
Reference macOS baseline: `PasswordMonitor v1.13.0` + `feat/daily-update-check-cooldown` (24h).

## Core UX Principles

1. **Tray-first for glanceable status, Window-first for actions and diagnostics**: the notification-area tray icon and compact main status window surface countdown and primary actions; Settings, Logs, Password Change, Modal Expiration Alert, and About open as clean native WinUI 3 windows.
2. **Single source of truth**: tray icon/tooltip, main status window, Windows toast notifications, modal expiration alert, and About all consume the same semantic `AppSemanticState` (#25).
3. **Calm clarity with unmistakable urgency**: **Summer Night** (dark) and **Clear Sky** (light) themes stay calm during healthy days, while **Weekend Guard** highlights Friday 16:00 – Monday 08:00:00 expirations in bold danger color with non-color cues.
4. **Actionable recovery**: every offline/VPN/domain/error state explains what happened and what to do next without infrastructure trivia (#31).
5. **Non-trapping critical updates**: critical update blockers prevent normal workflows until updated, while keeping Update, Retry, Logs, About, and Quit reachable.
6. **Deliberate security UX**: domain password change (#11) keeps persistent success/error result panels and verified Windows post-change guidance (#12) without auto-closing.

## Information Architecture (7 Surfaces for `v1.0.0`)

1. **System Tray Icon & Context Menu** (`#4`): status icon, localized tooltip, quick actions (`Open status`, `Check now`, `Change password`, `Settings`, `Logs`, `About`, `Quit`).
2. **Main Status Window** (`#4`): hero remaining countdown (`days` / `hours` < 24h / `minutes` < 1h), exact date + weekday with Weekend Guard highlight, remaining lifetime progress bar, domain connectivity badge, subtle update badge, grouped actions (`Check now`, `Change password`, `Settings`, `Logs`) and footer (`About`, `Quit`).
3. **Modal Expiration Alert Window** (`#35`): strict two-line countdown (`days` on line 1, live `HH:mm:ss` on line 2), Weekend Guard highlight, `Change password`, `Snooze (3h)`, `Dismiss` / `End test`, and expandable Windows Post-Change Guidance card.
4. **Settings Window** (`#10`): 4-tab icon rail (`General`, `Notifications`, `Directory`, `Advanced`) with `Ctrl+1`..`Ctrl+4` keyboard shortcuts.
5. **Domain Password Change Window** (`#11`, `#13`): current/new/confirm password inputs, live advisory strength meter, pre-flight DC reachability badge, persistent success/error result panels with `PM-PWD-*` codes and Windows SSO guidance (#12).
6. **Logs Window** (`#14`, `Ctrl+L`): Console-style severity filters (`All`, `Info`, `Warning`, `Error`, `Debug`), instant search, multi-line selection/copy, auto-refresh (`Immediate`, `1 min`, `5 min`), follow-latest, `Show in Explorer`, `Export`, `Clear`, and privacy banner.
7. **About & Updates Window** (`#18`): installed version, pre-PROD/Stable channel, package/publisher identity, single centralized update status & install panel, and links to Logs and Release Notes.

## Accessibility & Ergonomics

- Keyboard shortcuts: `Ctrl+1..4` (Settings tabs), `Ctrl+L` (Logs), `Esc` (safe dialog close), full logical Tab order.
- Validated at 100%, 125%, 150%, and 200% Windows display scaling in both EN and PL.
- Status never relies on color alone (always icon + text + `AutomationProperties.Name`).
