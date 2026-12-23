# Contributing to PasswordMonitor for Windows

Thank you for contributing to PasswordMonitor for Windows! This project is licensed under the [MIT License](LICENSE).

## Development Requirements (Target Windows Environment)

- **OS**: Windows 10 (version 2004 / build 19041+) or Windows 11
- **SDK**: .NET 10 LTS SDK (pinned in `global.json`) with Windows App SDK `1.8.x`
- **Build Tools**: Visual Studio 2022/2026 or .NET CLI with Windows targeting enabled
- **Python**: Python 3.9+ (for Theme Guard and Localization Guard scripts)
- **Git / GitHub CLI**: Git 2.40+, `gh` CLI

## Local Validation Commands

```powershell
# Run Theme Guard (zero hardcoded UI colors/spacing/radii in XAML views)
python scripts/check_theme_guard.py

# Run Localization Guard (EN/PL key parity & placeholders)
python scripts/check_localizations.py

# Run Unit, Mocked Integration, and Security Negative tests
dotnet test tests/PasswordMonitor.Windows.Tests/PasswordMonitor.Windows.Tests.csproj -c Release --filter "Tier=Unit|Tier=MockedIntegration|Tier=SecurityNegative"

# Build solution
dotnet build PasswordMonitor.Windows.sln -c Release

# Publish self-contained x64 verification bundle
dotnet publish src/PasswordMonitor.Windows.App/PasswordMonitor.Windows.App.csproj -c Release -r win-x64 --self-contained true -p:Platform=x64 -p:PublishTrimmed=false -p:PublishSingleFile=false -p:PublishReadyToRun=false -o publish/win-x64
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
