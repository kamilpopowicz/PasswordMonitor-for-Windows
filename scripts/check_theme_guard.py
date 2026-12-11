#!/usr/bin/env python3
"""Theme Guard CI check for PasswordMonitor for Windows.

Ensures XAML views and controls reference centralized ThemeTokens / LayoutTokens
instead of hardcoding raw hex colors or inline RGB values.
"""
import pathlib
import re
import sys

ROOT = pathlib.Path(__file__).resolve().parent.parent
APP_DIR = ROOT / "src" / "PasswordMonitor.Windows.App"
SCAN_DIRS = [APP_DIR / "Views", APP_DIR / "Controls"]
HEX_COLOR_RE = re.compile(r'["\']#[0-9A-Fa-f]{6,8}["\']')
INLINE_BRUSH_ATTR_RE = re.compile(
    r'\b(?:Background|Foreground|BorderBrush|Fill|Stroke)\s*=\s*"(?!(?:\{ThemeResource|\{StaticResource|Transparent"))[^"]+"',
)


def main() -> int:
    violations: list[str] = []
    for scan_dir in SCAN_DIRS:
        if not scan_dir.exists():
            continue
        for xaml in sorted(scan_dir.rglob("*.xaml")):
            rel = xaml.relative_to(ROOT)
            for lineno, line in enumerate(xaml.read_text(encoding="utf-8").splitlines(), start=1):
                if HEX_COLOR_RE.search(line):
                    violations.append(f"{rel}:{lineno}: hardcoded hex color found -> {line.strip()}")
                if INLINE_BRUSH_ATTR_RE.search(line):
                    violations.append(f"{rel}:{lineno}: non-token brush literal found -> {line.strip()}")

    if violations:
        print("Theme Guard FAILED with violations:", file=sys.stderr)
        for v in violations:
            print(f"  - {v}", file=sys.stderr)
        return 1

    print("Theme Guard PASSED: zero hardcoded colors or non-token brushes in Views/Controls.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
