DSN Now Wallpaper — Windows (Unofficial)
=========================================

A small desktop wallpaper that shows live NASA/JPL Deep Space Network status.
Unofficial project; not affiliated with NASA or JPL.

Requirements
------------
- Windows 10 22H2 / Windows 11 (x64)
- Microsoft Edge WebView2 Runtime (usually already installed on Windows 10/11)
- No .NET runtime needed: this is a self-contained single executable

Quick start
-----------
1. Put the executable anywhere (for example D:\Tools\DSNWallpaper).
2. Double-click the executable.
3. There is no main window; the app lives in the system tray (dish icon).
4. The wallpaper appears behind desktop icons on the primary display.
5. Click an antenna directly on the wallpaper, or open the interactive panel
   from the tray, to change the focused target.

Mouse interaction
-----------------
The wallpaper window is attached below the desktop icon layer (SHELLDLL_DefView).
A low-level mouse hook forwards clicks that land on the antenna deck or the
target chips to the embedded WebView, and swallows those clicks so Explorer
does not start a desktop selection. Clicks outside the UI are passed through.
Only the primary display is supported.

Tray menu
---------
- Open Interactive Panel
- Pause Refresh
- Show Wallpaper
- Settings...
- Start with Windows
- Open NASA DSN Now
- Open Data Folder
- View Log
- About
- Exit

Exiting removes the wallpaper layer and leaves your desktop wallpaper untouched.

Settings
--------
- Refresh interval: 5-60 seconds (5 matches NASA DSN Now)
- Show antenna signal effects
- Show orbit decoration
- Start with Windows
- Enable developer tools (restart required)

Data
----
- Live XML: https://eyes.nasa.gov/dsn/data/dsn.xml (polled every 5 seconds)
- The configuration snapshot is embedded in the executable
- Last successful data is cached; STALE after 5 minutes, OFFLINE after 3 failures
- Refresh pauses automatically for fullscreen apps and the lock screen
- Data and imagery courtesy NASA/JPL-Caltech Deep Space Network

Files
-----
DSNWallpaper*.exe   self-contained single executable (about 72 MB)
README.txt          this file
LICENSE             GPL-3.0
ATTRIBUTION.txt     data and imagery attribution

The web assets are embedded inside the exe and extracted to:
  %LOCALAPPDATA%\DSNWallpaper\web

Logs and settings:
  %LOCALAPPDATA%\DSNWallpaper\settings.json
  %LOCALAPPDATA%\DSNWallpaper\DSNWallpaper.log
  %LOCALAPPDATA%\DSNWallpaper\WebView2\

Uninstall
---------
1. Tray -> Exit.
2. Delete the executable.
3. If Start with Windows was enabled, turn it off in Settings or delete:
   HKCU\Software\Microsoft\Windows\CurrentVersion\Run\DSNWallpaper
4. Optionally delete %LOCALAPPDATA%\DSNWallpaper.

Troubleshooting
---------------
- No tray icon: check DSNWallpaper.log; WebView2 may be missing.
- Black wallpaper: make sure the exe is not blocked by antivirus; check the log.
- Show Desktop hides the wallpaper: press Win+D again; this is normal WorkerW behavior.
- Fullscreen games pause the wallpaper; it resumes when you leave fullscreen.
- First run may show SmartScreen because the exe is unsigned. Choose
  "More info" -> "Run anyway".

