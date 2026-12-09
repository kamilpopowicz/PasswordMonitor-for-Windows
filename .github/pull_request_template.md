## Summary

<!-- Brief description of what changes this PR introduces and why. -->

## Related Issue

Closes #<!-- issue number -->

## Validation Checklist

- [ ] PR title follows Conventional Commits format (`feat:`, `fix:`, `chore:`, `docs:`, etc.)
- [ ] Unit and mocked integration tests pass (`dotnet test`) for declared test tiers
- [ ] Theme Guard (`scripts/check_theme_guard.py`) passes with zero violations (when applicable)
- [ ] Localization Guard (`scripts/check_localizations.py`) passes with EN/PL parity (when applicable)
- [ ] Solution builds cleanly in Debug and Release configurations on Windows
- [ ] No passwords, tokens, raw LDAP payloads, or unmasked PII are logged or persisted
- [ ] No Windows Credential Manager entries are modified or deleted
