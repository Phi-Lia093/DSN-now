using System.Globalization;
using System.Text.Json;
using Microsoft.Web.WebView2.WinForms;

namespace DSNWallpaper;

internal sealed class WallpaperForm : Form
{
    private readonly WebView2 _webView;
    private readonly List<RectangleF> _hitRects = new();
    private Settings _settings;
    private AttachResult _attach;
    private bool _paused;

    public WallpaperForm(Settings settings)
    {
        _settings = settings.Clone();
        var bounds = Screen.PrimaryScreen?.Bounds ?? new Rectangle(0, 0, 1920, 1080);

        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        Location = new Point(-20000, -20000);
        Size = bounds.Size;
        MinimumSize = Size.Empty;
        MaximumSize = Size.Empty;
        BackColor = Color.FromArgb(5, 7, 10);
        Text = "DSN Wallpaper";
        DoubleBuffered = true;

        _webView = new WebView2
        {
            Dock = DockStyle.Fill,
            DefaultBackgroundColor = Color.FromArgb(5, 7, 10),
        };
        Controls.Add(_webView);

        Log.Write($"WallpaperForm created, bounds={bounds}");
    }

    public AttachStrategy Strategy => _attach.Strategy;
    public IntPtr DesktopParent => _attach.Parent;
    public bool IsInitialized { get; private set; }
    public int HitRectCount => _hitRects.Count;

    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= (int)NativeMethods.WS_EX_NOACTIVATE | (int)NativeMethods.WS_EX_TOOLWINDOW;
            return cp;
        }
    }

    public AttachResult AttachToDesktop()
    {
        var bounds = Screen.PrimaryScreen?.Bounds ?? new Rectangle(0, 0, 1920, 1080);
        _attach = DesktopHost.Attach(Handle, bounds);
        return _attach;
    }

    public async Task InitializeAsync()
    {
        await WebViewHost.InitializeAsync(_webView, "https://dsn.local/index.html", _settings,
            core => core.WebMessageReceived += OnWebMessage);
        IsInitialized = true;
        if (_paused) SetPaused(true);
    }

    private void OnWebMessage(object? sender, Microsoft.Web.WebView2.Core.CoreWebView2WebMessageReceivedEventArgs e)
    {
        try
        {
            using var doc = JsonDocument.Parse(e.WebMessageAsJson);
            var root = doc.RootElement;
            if (!root.TryGetProperty("type", out var type) || type.GetString() != "hitmap") return;
            if (!root.TryGetProperty("rects", out var rects) || rects.ValueKind != JsonValueKind.Array) return;

            _hitRects.Clear();
            foreach (var item in rects.EnumerateArray())
            {
                _hitRects.Add(new RectangleF(
                    item.GetProperty("x").GetSingle(),
                    item.GetProperty("y").GetSingle(),
                    item.GetProperty("w").GetSingle(),
                    item.GetProperty("h").GetSingle()));
            }
            Log.Write($"Hitmap updated: {_hitRects.Count} interactive rects");
        }
        catch (Exception ex)
        {
            Log.Write("Invalid hitmap message: " + ex.Message);
        }
    }

    /// <summary>Map a screen point to the WebView's CSS pixel coordinate space.</summary>
    public bool TryMapToCss(Point screenPoint, out double cssX, out double cssY)
    {
        cssX = cssY = 0;
        if (!IsInitialized || _webView.IsDisposed || _webView.Handle == IntPtr.Zero) return false;

        NativeMethods.GetWindowRect(_webView.Handle, out var rect);
        if (rect.Width <= 0 || rect.Height <= 0) return false;

        var scale = _webView.DeviceDpi / 96.0 * _webView.ZoomFactor;
        if (scale <= 0) return false;

        cssX = (screenPoint.X - rect.Left) / scale;
        cssY = (screenPoint.Y - rect.Top) / scale;
        return cssX >= 0 && cssY >= 0 && cssX <= rect.Width / scale && cssY <= rect.Height / scale;
    }

    public bool HitTestCss(double cssX, double cssY)
    {
        if (!IsInitialized || _paused) return false;
        foreach (var r in _hitRects)
        {
            if (cssX >= r.Left && cssX <= r.Right && cssY >= r.Top && cssY <= r.Bottom) return true;
        }
        return false;
    }

    public void DispatchClick(double cssX, double cssY)
    {
        var core = _webView.CoreWebView2;
        if (core == null) return;
        var x = cssX.ToString("F1", CultureInfo.InvariantCulture);
        var y = cssY.ToString("F1", CultureInfo.InvariantCulture);
        var js = $"document.elementFromPoint({x},{y})?.closest('.dish,.target-chip')?.click();";
        _ = core.ExecuteScriptAsync(js);
    }

    public void ApplySettings(Settings settings)
    {
        _settings = settings.Clone();
        if (IsInitialized) WebViewHost.ApplySettings(_webView.CoreWebView2, _settings);
    }

    public void SetPaused(bool paused)
    {
        _paused = paused;
        if (!IsInitialized) return;
        _webView.Visible = !paused;
        WebViewHost.Pause(_webView.CoreWebView2, paused);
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
