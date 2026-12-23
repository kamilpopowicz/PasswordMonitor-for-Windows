# Changelog

## [0.9.1-rc.1](https://github.com/kamilpopowicz/PasswordMonitor-for-Windows/compare/v0.9.0-rc.1...v0.9.1-rc.1) (2026-12-23)


### Added

* **core,ui:** implement M1 UX/theme/localization guards and M2 read-only vertical slice (v0.2.0) ([2480fc2](https://github.com/kamilpopowicz/PasswordMonitor-for-Windows/commit/2480fc26a7f204906f283bef4c1f4acc3bbd6285))
* **expiry:** add offline holiday calendar and workday-aware warning threshold shift ([5cc426c](https://github.com/kamilpopowicz/PasswordMonitor-for-Windows/commit/5cc426ce59219dd23f106a20c8f09905f9837e9c))
* **help:** add Windows-native in-app FAQ and contextual troubleshooting ([113104c](https://github.com/kamilpopowicz/PasswordMonitor-for-Windows/commit/113104cf9a97c914b22decdec0120388db593d28))
* **m3-m6:** implement Settings, Alert, Password Change, 24h Ed25519 Updater, Release CI and Security/QA foundation (v0.9.0-rc.1) ([ab22374](https://github.com/kamilpopowicz/PasswordMonitor-for-Windows/commit/ab22374324b452617d3741f5d6fd9211fdb87954))
* **parity:** add offline holiday threshold shift and in-app FAQ troubleshooting ([73581b1](https://github.com/kamilpopowicz/PasswordMonitor-for-Windows/commit/73581b18ce8240d6a0d4ed7675378464cf6a8194))
* **settings:** add Help section with question mark icon to left navigation rail ([3c37d47](https://github.com/kamilpopowicz/PasswordMonitor-for-Windows/commit/3c37d4772866b57a33bdbe1a025df506cae4c87c))
* **ux:** hide main window to tray on close, send Windows system notifications, and add Simple/Advanced mode toggle ([829544a](https://github.com/kamilpopowicz/PasswordMonitor-for-Windows/commit/829544adfbd0e5bd5de51ffda1e82da7d98066d4))
* **windows:** implement full M1-M6 pre-PROD release candidate (v0.9.0-rc.1) ([87ea691](https://github.com/kamilpopowicz/PasswordMonitor-for-Windows/commit/87ea69199a1eb461311fb42313b6a456d1990f27))
* **windows:** polish UI layout, native toasts, tray hide, Simple/Advanced mode, and auto-release ([1573ad4](https://github.com/kamilpopowicz/PasswordMonitor-for-Windows/commit/1573ad4737bee597bf065ed36b2eb32b7b75f3ff))


### Fixed

* **app:** address review findings for toast notifications, live localization, single-instance wake, and layout bounds ([5e641bb](https://github.com/kamilpopowicz/PasswordMonitor-for-Windows/commit/5e641bb249ee26e2fe388024fbf8cd0fe94b5844))
* **core:** fix weekday capitalization string interpolation ([83a2371](https://github.com/kamilpopowicz/PasswordMonitor-for-Windows/commit/83a23714569dde977e91e2d9cd19e11cb3b91aa7))
* **platform:** qualify System.IO.Directory calls to resolve namespace shadowing ([11d8614](https://github.com/kamilpopowicz/PasswordMonitor-for-Windows/commit/11d86148f05627e0ebe60cb125392a31f6af4d14))
* **ui:** polish window sizing, macOS layout parity, post-change steps, and self-contained publish ([6e7b401](https://github.com/kamilpopowicz/PasswordMonitor-for-Windows/commit/6e7b4010006c389de58f2a3d72c92d1bf8a00c41))
