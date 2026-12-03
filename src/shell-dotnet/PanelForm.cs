using Microsoft.Web.WebView2.WinForms;

namespace DSNWallpaper;

internal sealed class PanelForm : Form
{
    private readonly WebView2 _webView;
    private Settings _settings;
    private bool _initialized;

    public PanelForm(Settings settings)
    {
        _settings = settings.Clone();

        Text = "DSN Now · Interactive Panel";
        StartPosition = FormStartPosition.CenterScreen;
        var area = Screen.PrimaryScreen?.WorkingArea ?? new Rectangle(0, 0, 1920, 1080);
        ClientSize = new Size(
            Math.Min(2400, (int)(area.Width * 0.9)),
            Math.Min(1500, (int)(area.Height * 0.9)));
        MinimumSize = new Size(1100, 680);
        BackColor = Color.FromArgb(5, 7, 10);
        Icon = AppIcon.Get();

        _webView = new WebView2
        {
            Dock = DockStyle.Fill,
            DefaultBackgroundColor = Color.FromArgb(5, 7, 10),
        };
        Controls.Add(_webView);
        Log.Write("PanelForm created");
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        NativeMethods.EnableDarkTitleBar(Handle);
    }

    protected override async void OnShown(EventArgs e)    {
        base.OnShown(e);
        Activate();
        NativeMethods.SetForegroundWindow(Handle);
        try
        {
            await WebViewHost.InitializeAsync(_webView, "https://dsn.local/index.html", _settings);
            _initialized = true;
            WebViewHost.ApplySettings(_webView.CoreWebView2, _settings);
        }
        catch (Exception ex)
        {
            Log.Write($"PanelForm init failed: {ex}");
            MessageBox.Show(this, "Failed to initialize the interactive panel:\r\n" + ex.Message,
                "DSN Wallpaper", MessageBoxButtons.OK, MessageBoxIcon.Error);
            Close();
        }
    }

    public void ApplySettings(Settings settings)
    {
        _settings = settings.Clone();
        if (_initialized) WebViewHost.ApplySettings(_webView.CoreWebView2, _settings);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _webView.Dispose();
        }
        base.Dispose(disposing);
    }
}
