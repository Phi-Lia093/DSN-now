# Changelog

All notable changes to this project are documented here.

## [1.0.0] — 2026-12-03

### Added

- Native Windows shell (.NET 8 / WinForms + WebView2) with a self-contained single-file executable.
- Desktop wallpaper attachment via `WorkerW`, with `Progman` and bottom-overlay fallbacks.
- Tray menu: interactive panel, show/hide wallpaper, pause refresh, settings, start with Windows, data folder, log, about, exit.
- Settings window: refresh interval 5–60 s, signal effects, orbit decoration, start with Windows, developer tools.
- Direct wallpaper clicking through a low-level mouse hook plus a front-end hitmap.
- Fullscreen and lock-screen auto-pause.
- Explorer restart detection and wallpaper re-creation.
- High-DPI zoom compensation for a stable 1600 CSS-pixel layout.
- Single-file packaging with embedded `wwwroot.zip`, extracted to `%LOCALAPPDATA%\DSNWallpaper\web`.
- Lively web wallpaper package with Lively properties.
- Complete DSN readout: spacecraft, antenna, uplink and downlink fields.
- `LIVE` / `STALE` / `OFFLINE` states with local cache.
- English UI, tray menu, settings, dialogs and Lively property labels.

### Fixed

- Antenna transmit/receive GIFs are now centered over each dish, with up/down offset and reduced height so they no longer overlap target acronyms.
- Brand moved above the station deck to keep the top-left desktop icon area clear.
- Responsive layout for 1280×720 CSS viewports.
- Wallpaper no longer leaves the `wwwroot` folder as an external dependency.

### Known limitations

- Primary display only.
- Windows `Show desktop` hides the WorkerW-hosted wallpaper until pressed again.
- Unsigned executable; SmartScreen may prompt on first launch.
- DSN XML feed is unofficial and may change.
