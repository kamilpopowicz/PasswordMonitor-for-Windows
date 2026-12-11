#!/usr/bin/env python3
"""Localization Guard CI check for PasswordMonitor for Windows.

Validates EN (en-US) and PL (pl-PL) .resw catalogs for:
- 100% key parity
- zero empty values
- identical format placeholders ({0}, {1}, ...)
- zero leaked macOS-only terms (Keychain, Finder, Menu bar, LaunchAgent)
"""
import pathlib
import re
import sys
import xml.etree.ElementTree as ET

ROOT = pathlib.Path(__file__).resolve().parent.parent
STRINGS_DIR = ROOT / "src" / "PasswordMonitor.Windows.App" / "Strings"
EN_FILE = STRINGS_DIR / "en-US" / "Resources.resw"
PL_FILE = STRINGS_DIR / "pl-PL" / "Resources.resw"
PLACEHOLDER_RE = re.compile(r"\{(\d+)(?::[^}]*)?\}")
FORBIDDEN_MACOS_TERMS = re.compile(r"\b(?:Keychain|Finder|LaunchAgent|SMAppService|MenuBarExtra)\b", re.IGNORECASE)


def load_resw(path: pathlib.Path) -> dict[str, str]:
    tree = ET.parse(path)
    entries: dict[str, str] = {}
    for data in tree.getroot().findall("data"):
        name = data.attrib.get("name", "").strip()
        val_el = data.find("value")
        value = val_el.text if (val_el is not None and val_el.text is not None) else ""
        if name:
            entries[name] = value
    return entries


def main() -> int:
    errors: list[str] = []
    if not EN_FILE.exists() or not PL_FILE.exists():
        print(f"Localization Guard FAILED: missing {EN_FILE} or {PL_FILE}", file=sys.stderr)
        return 1

    en = load_resw(EN_FILE)
    pl = load_resw(PL_FILE)

    missing_in_pl = sorted(set(en) - set(pl))
    missing_in_en = sorted(set(pl) - set(en))
    for k in missing_in_pl:
        errors.append(f"Missing in pl-PL: {k}")
    for k in missing_in_en:
        errors.append(f"Missing in en-US: {k}")

    for locale, catalog in (("en-US", en), ("pl-PL", pl)):
        for k, v in sorted(catalog.items()):
            if not v.strip():
                errors.append(f"Empty value in {locale}: {k}")
            if FORBIDDEN_MACOS_TERMS.search(v):
                errors.append(f"macOS-only term leaked in {locale}/{k}: {v}")

    for k in sorted(set(en) & set(pl)):
        en_ph = sorted(PLACEHOLDER_RE.findall(en[k]))
        pl_ph = sorted(PLACEHOLDER_RE.findall(pl[k]))
        if en_ph != pl_ph:
            errors.append(f"Placeholder mismatch for {k}: en-US={en_ph} vs pl-PL={pl_ph}")

    if errors:
        print("Localization Guard FAILED:", file=sys.stderr)
        for e in errors:
            print(f"  - {e}", file=sys.stderr)
        return 1

    print(f"Localization Guard PASSED: {len(en)} EN/PL keys verified with matching placeholders.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
