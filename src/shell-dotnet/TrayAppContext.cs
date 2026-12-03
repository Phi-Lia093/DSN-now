using System.Diagnostics;

namespace DSNWallpaper;

internal sealed class TrayAppContext : ApplicationContext
{
    private readonly Settings _settings;
    private readonly NotifyIcon _tray;
    private readonly System.Windows.Forms.Timer _supervisor;
    private readonly ToolStripMenuItem _showItem;
    private readonly ToolStripMenuItem _pauseItem;
    private readonly ToolStripMenuItem _startupItem;

    private WallpaperForm? _wallpaper;
    private PanelForm? _panel;
    private MouseForwarder? _mouseForwarder;
    private AttachStrategy _strategy;
    private bool _userPaused;
    private bool _paused;
    private bool _recreating;
    private bool _exiting;

    public TrayAppContext()
    {
        _settings = Settings.Load();
        if (Autostart.IsEnabled() != _settings.StartWithWindows)
        {
            Autostart.Set(_settings.StartWithWindows);
        }

        var menu = new ContextMenuStrip { ShowImageMargin = false };

        var panelItem = new ToolStripMenuItem("Open Interactive Panel", null, (_, _) => OpenPanel())
        {
            Font = new Font(menu.Font, FontStyle.Bold),
        };
        _pauseItem = new ToolStripMenuItem("Pause Refresh", null, (_, _) => TogglePause())
        {
            CheckOnClick = false,
        };
        _showItem = new ToolStripMenuItem("Show Wallpaper", null, (_, _) => ToggleWallpaper())
        {
            Checked = _settings.WallpaperEnabled,
            CheckOnClick = false,
        };
        var settingsItem = new ToolStripMenuItem("Settings…", null, (_, _) => OpenSettings());
        _startupItem = new ToolStripMenuItem("Start with Windows", null, (_, _) => ToggleAutostart())
        {
            Checked = _settings.StartWithWindows,
            CheckOnClick = false,
        };
        var officialItem = new ToolStripMenuItem("Open NASA DSN Now", null, (_, _) => OpenOfficial());
        var folderItem = new ToolStripMenuItem("Open Data Folder", null, (_, _) => OpenDataFolder());
        var logItem = new ToolStripMenuItem("View Log", null, (_, _) => OpenLog());
        var aboutItem = new ToolStripMenuItem("About", null, (_, _) => ShowAbout());
        var exitItem = new ToolStripMenuItem("Exit", null, (_, _) => ExitApp());

        menu.Items.AddRange(new ToolStripItem[]
        {
            panelItem,
            new ToolStripSeparator(),
            _showItem,
            _pauseItem,
            new ToolStripSeparator(),
            settingsItem,
            _startupItem,
            new ToolStripSeparator(),
            officialItem,
            folderItem,
            logItem,
            new ToolStripSeparator(),
            aboutItem,
            exitItem,
        });

        _tray = new NotifyIcon
        {
            Icon = AppIcon.Get(),
            Text = "DSN Now Wallpaper",
            Visible = true,
            ContextMenuStrip = menu,
        };
        _tray.DoubleClick += (_, _) => OpenPanel();

        _supervisor = new System.Windows.Forms.Timer { Interval = 2000 };
        _supervisor.Tick += (_, _) => Supervise();
        _supervisor.Start();

        Application.Idle += StartOnce;
        Log.Write("TrayAppContext started");
    }

    private async void StartOnce(object? sender, EventArgs e)
    {
        Application.Idle -= StartOnce;
        if (_settings.WallpaperEnabled)
        {
            await EnsureWallpaperAsync();
        }
    }

    private async Task EnsureWallpaperAsync()
    {
        if (_exiting || _recreating) return;
        _recreating = true;
        try
        {
            if (_wallpaper != null && !_wallpaper.IsDisposed)
            {
                if (DesktopHost.IsAttached(_wallpaper.Handle, _strategy, out _)) return;
                Log.Write("Wallpaper lost its desktop parent; recreating");
                _wallpaper.Dispose();
                _wallpaper = null;
            }

            if (!_settings.WallpaperEnabled) return;

            var form = new WallpaperForm(_settings);
            form.Show();
            var result = form.AttachToDesktop();
            _strategy = result.Strategy;
            await form.InitializeAsync();
            _wallpaper = form;
            _paused = false;

            if (_mouseForwarder == null)
            {
                _mouseForwarder = new MouseForwarder(() => _wallpaper);
                _mouseForwarder.Start();
            }

            Log.Write($"Wallpaper ready: strategy={_strategy}, parent=0x{result.Parent.ToInt64():X}");
            if (_strategy == AttachStrategy.BottomOverlay)
            {
                _tray.ShowBalloonTip(4000, "DSN Wallpaper",
                    "Compatibility mode: desktop WorkerW not found, using a bottom overlay.",
                    ToolTipIcon.Info);
            }
        }
        catch (Exception ex)
        {
            Log.Write($"EnsureWallpaperAsync failed: {ex}");
            _wallpaper?.Dispose();
            _wallpaper = null;
            _tray.ShowBalloonTip(5000, "DSN Wallpaper",
                "Failed to initialize the wallpaper. See the log for details.\r\n" + ex.Message,
                ToolTipIcon.Error);
        }
        finally
        {
            _recreating = false;
        }
    }

    private void Supervise()
    {
        if (_exiting) return;

        if (!_settings.WallpaperEnabled)
        {
            if (_wallpaper != null && !_wallpaper.IsDisposed)
            {
                _wallpaper.Dispose();
                _wallpaper = null;
            }
            return;
        }

        if (_wallpaper == null || _wallpaper.IsDisposed)
        {
            _ = EnsureWallpaperAsync();
            return;
        }

        if (!DesktopHost.IsAttached(_wallpaper.Handle, _strategy, out _))
        {
            Log.Write("Supervisor detected detached wallpaper");
            _ = EnsureWallpaperAsync();
            return;
        }

        var bounds = Screen.PrimaryScreen?.Bounds;
        if (bounds.HasValue) DesktopHost.EnsureBounds(_wallpaper.Handle, bounds.Value);

        var shouldPause = _userPaused || NativeMethods.IsFullscreenApp();
        if (_wallpaper.IsInitialized && shouldPause != _paused)
        {
            _paused = shouldPause;
            _wallpaper.SetPaused(shouldPause);
        }
    }

    private void ToggleWallpaper()
    {
        _settings.WallpaperEnabled = !_settings.WallpaperEnabled;
        _settings.Save();
        _showItem.Checked = _settings.WallpaperEnabled;

        if (_settings.WallpaperEnabled)
        {
            _ = EnsureWallpaperAsync();
        }
        else if (_wallpaper != null)
        {
            _wallpaper.Dispose();
            _wallpaper = null;
        }
    }

    private void TogglePause()
    {
        _userPaused = !_userPaused;
        _pauseItem.Checked = _userPaused;
        _wallpaper?.SetPaused(_userPaused);
        _paused = _userPaused;
    }

    private void ToggleAutostart()
    {
        _settings.StartWithWindows = !_settings.StartWithWindows;
        _settings.Save();
        Autostart.Set(_settings.StartWithWindows);
        _startupItem.Checked = _settings.StartWithWindows;
    }

    private void OpenPanel()
    {
        if (_panel != null && !_panel.IsDisposed)
        {
            if (_panel.WindowState == FormWindowState.Minimized)
                _panel.WindowState = FormWindowState.Normal;
            _panel.Activate();
            return;
        }

        _panel = new PanelForm(_settings);
        _panel.FormClosed += (_, _) => _panel = null;
        _panel.Show();
    }

    private void OpenSettings()
    {
        using var form = new SettingsForm(_settings, ApplySettings);
        form.ShowDialog();
    }

    private void ApplySettings(Settings next)
    {
        _settings.PollSeconds = next.PollSeconds;
        _settings.ShowSignals = next.ShowSignals;
        _settings.ShowOrbits = next.ShowOrbits;
        _settings.StartWithWindows = next.StartWithWindows;
        _settings.DevTools = next.DevTools;
        _settings.Save();
        Autostart.Set(_settings.StartWithWindows);
        _startupItem.Checked = _settings.StartWithWindows;

        _wallpaper?.ApplySettings(_settings);
        _panel?.ApplySettings(_settings);
    }

    private static void OpenOfficial()
    {
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = "https://eyes.nasa.gov/apps/dsn-now/dsn.html",
                UseShellExecute = true,
            });
        }
        catch (Exception ex)
        {
            Log.Write($"OpenOfficial failed: {ex.Message}");
        }
    }

    private static void OpenDataFolder()
    {
        try
        {
            Process.Start(new ProcessStartInfo { FileName = Paths.DataDir, UseShellExecute = true });
        }
        catch (Exception ex)
        {
            Log.Write($"OpenDataFolder failed: {ex.Message}");
        }
    }

    private static void OpenLog()
    {
        try
        {
            if (File.Exists(Paths.LogPath))
            {
                Process.Start(new ProcessStartInfo { FileName = Paths.LogPath, UseShellExecute = true });
            }
            else
            {
                OpenDataFolder();
            }
        }
        catch (Exception ex)
        {
            Log.Write($"OpenLog failed: {ex.Message}");
        }
    }

    private void ShowAbout()
    {
        MessageBox.Show(
            "DSN Now Wallpaper 1.0.0\r\n\r\n" +
            "Unofficial project, not affiliated with NASA or JPL.\r\n" +
            "Data and imagery courtesy NASA/JPL-Caltech Deep Space Network.\r\n\r\n" +
            "The wallpaper layer forwards clicks on antennas. You can also use Open Interactive Panel.",
            "About DSN Now Wallpaper",
            MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private void ExitApp()
    {
        if (_exiting) return;
        _exiting = true;
        _supervisor.Stop();
        _tray.Visible = false;
        _mouseForwarder?.Dispose();
        _mouseForwarder = null;

        try
        {
            _panel?.Close();
            _wallpaper?.Close();
        }
        catch (Exception ex)
        {
            Log.Write($"Exit cleanup: {ex.Message}");
        }

        _tray.Dispose();
        Log.Write("TrayAppContext exited");
        ExitThread();
    }
}

