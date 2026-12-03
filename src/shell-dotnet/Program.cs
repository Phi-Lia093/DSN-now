namespace DSNWallpaper;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);

        try
        {
            EmbeddedAssets.EnsureExtracted();
        }
        catch (Exception ex)
        {
            Log.Write("Embedded assets failed: " + ex);
            MessageBox.Show("Failed to unpack embedded web assets:\r\n" + ex.Message,
                "DSN Wallpaper", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        if (HasArg(args, "--diagnose"))
        {
            Diagnostics.Run();
            return;
        }

        if (HasArg(args, "--attach-test"))
        {
            AttachTest.Run();
            return;
        }

        if (HasArg(args, "--panel"))
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            using var panel = new PanelForm(Settings.Load());
            Application.Run(panel);
            return;
        }

        var autostart = HasArg(args, "--autostart");

        using var mutex = new Mutex(initiallyOwned: true, name: @"Local\DSNWallpaper", out var created);
        if (!created)
        {
            if (!autostart)
            {
                MessageBox.Show("DSN Wallpaper is already running.\r\nCheck the system tray icon.",
                    "DSN Wallpaper", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            return;
        }

        try
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new TrayAppContext());
        }
        catch (Exception ex)
        {
            Log.Write("Fatal: " + ex);
            MessageBox.Show("DSN Wallpaper failed to start:\r\n" + ex.Message,
                "DSN Wallpaper", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private static bool HasArg(string[] args, string value) =>
        args.Any(a => string.Equals(a, value, StringComparison.OrdinalIgnoreCase));
}
