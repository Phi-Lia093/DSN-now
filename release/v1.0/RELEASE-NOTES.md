# DSN Now Wallpaper v1.0

**Release date:** 2026-12-03  
**Repository:** https://github.com/Phi-Lia093/DSN-now  
**Unofficial project — not affiliated with NASA or JPL.**

A live NASA/JPL Deep Space Network dashboard for the Windows desktop.

## Assets

| File | Size | SHA-256 |
|---|---:|---|
| `DSNWallpaper-v1.0-win-x64.exe` | 72.6 MB | `d674864c0e5aae80da8808206e68a33a74ed57d6cd5d326d6bfa61021c4ddc3b` |
| `DSN-Wallpaper-v1.0-lively.zip` | 0.38 MB | `72c51e59b9359d863e3d66601099a4b69fe8255693477539091ef7aaeb06f543` |

The native executable is self-contained: all web assets are embedded and unpacked
to `%LOCALAPPDATA%\DSNWallpaper\web` on first run. No .NET installation is required.
Microsoft Edge WebView2 Runtime is required (usually preinstalled on Windows 10/11).

## Highlights

- Madrid / Goldstone / Canberra with all 15 DSN antennas and live spacecraft targets.
- Official antenna line art and official transmit/receive signal GIFs, with selected-state white variants.
- Complete right-hand readout: spacecraft name/range/round-trip light time, antenna name/activity/azimuth/elevation/wind/mode, uplink source/band/power, downlink source/band/data rate/power.
- 5-second polling with `LIVE / STALE / OFFLINE` degradation and local cache.
- Native Windows shell: tray icon, settings, start with Windows, fullscreen/lock-screen pause, Explorer restart recovery.
- Direct clicks on wallpaper antennas via a low-level mouse hook and a front-end hitmap.
- High-DPI aware: keeps a 1600 CSS-pixel design width via WebView2 zoom.
- Strictly primary display only.
- Fully English UI and menus.
- Lively web wallpaper package for users who prefer Lively (supports direct mouse input too).

## Requirements

- Windows 10 22H2 or Windows 11, x64
- Microsoft Edge WebView2 Runtime
- No .NET runtime for the native exe (self-contained)
- Lively Wallpaper only for the Lively package

## Known limitations

- Primary display only; secondary displays are neither rendered nor clickable.
- Windows `Show desktop` (Win+D) hides the WorkerW-hosted wallpaper; press Win+D again to restore.
- The exe is unsigned; SmartScreen may ask for confirmation on first run.
- The DSN XML endpoint is public but unofficial and may change without notice.
- NASA/JPL/DSN names and imagery are used for attribution only; no official logo is used as the app icon.

## Data

Live feed: https://eyes.nasa.gov/dsn/data/dsn.xml  
Configuration snapshot: embedded in the application.  
Data and imagery courtesy NASA/JPL-Caltech Deep Space Network.

## License

GPL-3.0. See `LICENSE` and `ATTRIBUTION.txt`.
