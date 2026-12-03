namespace DSNWallpaper;

internal static class Paths
{
    public static string AppDir =>
        Path.GetDirectoryName(Environment.ProcessPath ?? Application.ExecutablePath)
        ?? AppContext.BaseDirectory;

    public static string WwwRoot
    {
        get
        {
            var dir = Path.Combine(DataDir, "web");
            Directory.CreateDirectory(dir);
            return dir;
        }
    }

    public static string DataDir
    {
        get
        {
            var dir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "DSNWallpaper");
            Directory.CreateDirectory(dir);
            return dir;
        }
    }

    public static string WebViewDataDir
    {
        get
        {
            var dir = Path.Combine(DataDir, "WebView2");
            Directory.CreateDirectory(dir);
            return dir;
        }
    }

    public static string SettingsPath => Path.Combine(DataDir, "settings.json");
    public static string LogPath => Path.Combine(DataDir, "DSNWallpaper.log");
    public static string DiagReportPath => Path.Combine(DataDir, "diagnose.txt");
    public static string DiagScreenshotPath => Path.Combine(DataDir, "attach-test.png");
}
