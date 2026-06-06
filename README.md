# PasswordMonitor for Windows

PasswordMonitor for Windows is the planned Windows implementation of the
PasswordMonitor app. It is based on the product contract of the macOS
PasswordMonitor project, but it is intended to be a native Windows application,
not a direct Swift port.

## Current Status

This repository is a private planning and implementation workspace.

- No public release exists yet.
- No Windows build is published yet.
- The first implementation target is a read-only Windows status MVP.
- Password change, updater, installer, and full platform parity require separate
  implementation and security validation before release.

## Intended Platform Direction

- Language/runtime: C# with the current supported .NET LTS compatible with the
  Windows App SDK toolchain.
- UI: WinUI 3 and Windows App SDK, with Win32/WinForms interop allowed for tray
  behavior when required.
- Directory integration: Windows-native AD/LDAP/NetAPI adapters.
- Distribution: MSIX/winget preferred, direct GitHub Releases only if the
  updater hardening requirements are satisfied.

## Source Project Reference

The reference product is the macOS PasswordMonitor repository:

https://github.com/kamilpopowicz/PasswordMonitor

The Windows version should preserve the product behavior where it makes sense,
but use Windows-native UX, security, release, and identity patterns.

## First Required Planning Item

Before any release pipeline is implemented, issue #1 must define the Windows
release tag, artifact, update manifest, signing, and update behavior contract.
