# Contributing to PasswordMonitor for Windows

Thank you for contributing to PasswordMonitor for Windows! This project is licensed under the [MIT License](LICENSE).

## Development Requirements (Target Windows Environment)

- **OS**: Windows 11 (or supported Windows 10 build)
- **SDK**: Current supported .NET LTS SDK compatible with Windows App SDK (locked in `docs/adr/ADR-001-platform-and-toolchain.md` during M0 #3)
- **Build Tools**: Visual Studio 2022+ or Build Tools with the **Windows App SDK C#** workload
- **Python**: Python 3.9+ (for Theme Guard and Localization Guard scripts)
- **Git / GitHub CLI**: Git 2.40+, `gh` CLI

> Note: The `.sln` and project scaffold (`src/PasswordMonitor.Windows.{Core,Platform,App}` and `tests/PasswordMonitor.Windows.Tests`) are created in M0 (#3). Once scaffolded, build and test commands below apply on every PR.

## Local Validation Commands (From M0 / M1 Onward)

```powershell
# Run Theme Guard (zero hardcoded UI colors/spacing/radii in XAML views)
python scripts/check_theme_guard.py

# Run Localization Guard (EN/PL key parity & placeholders)
python scripts/check_localizations.py

# Run Unit and Mocked Integration tests
dotnet test PasswordMonitor.Windows.sln -c Debug --filter "Tier=Unit|Tier=MockedIntegration|Tier=SecurityNegative"

# Build solution
dotnet build PasswordMonitor.Windows.sln -c Debug
```

## Pull Request Guidelines

### Conventional Commits for PR Titles

We use [Release Please](https://github.com/googleapis/release-please) to manage pre-PROD (`0.0.1` -> `0.x.y`) and PROD (`1.0.0+`) versioning and `changelog.md`. The `PR Title Guard` workflow validates all non-draft PR titles targeting `main`.

Format: `<type>(<scope>): <short description>` (scope is optional)

Allowed types: `feat`, `fix`, `docs`, `chore`, `refactor`, `perf`, `test`, `ci`, `build`, `style`.

Examples:
- `feat(expiry): implement Weekend Guard and expiration math parity`
- `fix(ad): enforce 30-second timeout on unreachable domain controller`
- `docs: update Windows QA matrix for sleep/wake verification`

### Design, Localization & Hygiene

- **Centralized Theme Tokens**: Never hardcode hex colors, spacing, or corner radii in XAML views; consume `Summer Night` / `Clear Sky` / `High Contrast` tokens from `Themes/` (#17).
- **Semantic Core, Localized UI**: Core and Platform services return semantic states and diagnostic codes (`PM-AD-*`, `PM-PWD-*`, `PM-UPD-*`); user-facing EN/PL copy belongs exclusively in resource files (#16, #31).
- **Clean Git History**: Keep PRs focused on a single issue and do not commit temporary planning notes, build outputs, or signing keys.

## Security & Privacy Rules

1. **Never log sensitive data**: Passwords, Kerberos tickets, tokens, credential blobs, and raw LDAP payloads must never be written to logs, stdout, cache, or crash dumps.
2. **Use stable diagnostic codes**: Operational errors must surface `PM-AD-*`, `PM-PWD-*`, or `PM-UPD-*` codes instead of raw exception text.
3. **Enforce per-user ACLs**: All local caches, settings, state files, logs, and Named Pipe IPC must be restricted to the current Windows user.
4. **Zero telemetry**: Do not introduce external analytics, crash-upload SDKs, or non-essential network calls.
