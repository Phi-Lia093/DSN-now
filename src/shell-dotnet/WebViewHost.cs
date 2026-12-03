using System.Globalization;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace DSNWallpaper;

internal static class WebViewHost
{
    private const string BrowserArguments =
        "--disable-features=CalculateNativeWinOcclusion " +
        "--disable-background-timer-throttling " +
        "--disable-renderer-backgrounding " +
        "--disable-backgrounding-occluded-windows";

    private static Task<CoreWebView2Environment>? _environment;

    public static Task<CoreWebView2Environment> GetEnvironmentAsync()
    {
        return _environment ??= CoreWebView2Environment.CreateAsync(
            browserExecutableFolder: null,
            userDataFolder: Paths.WebViewDataDir,
            options: new CoreWebView2EnvironmentOptions(BrowserArguments));
    }

    public static async Task InitializeAsync(WebView2 view, string url, Settings settings,
        Action<CoreWebView2>? onCoreReady = null)
    {
        var environment = await GetEnvironmentAsync();
        await view.EnsureCoreWebView2Async(environment);

        var core = view.CoreWebView2;
        onCoreReady?.Invoke(core);
        core.Settings.AreDefaultContextMenusEnabled = false;
        core.Settings.AreDevToolsEnabled = settings.DevTools;
        core.Settings.IsStatusBarEnabled = false;
        core.Settings.AreBrowserAcceleratorKeysEnabled = false;
        core.Settings.IsZoomControlEnabled = false;
        core.Settings.IsPasswordAutosaveEnabled = false;
        core.Settings.IsGeneralAutofillEnabled = false;

        core.SetVirtualHostNameToFolderMapping(
            "dsn.local",
            Paths.WwwRoot,
            CoreWebView2HostResourceAccessKind.Allow);

        ApplyZoom(view);
        view.SizeChanged += (_, _) => ApplyZoom(view);

        core.NavigationCompleted += (_, _) =>
        {
            ApplyZoom(view);
            ApplySettings(core, settings);
        };
        core.Navigate(url);
        ApplyZoom(view);
    }

    /// <summary>
    /// Keep the dashboard near its 1600 CSS-pixel design width on high-DPI
    /// displays, where 2560 physical pixels can mean only 1280 CSS pixels.
    /// Lower zoom gives the page a wider CSS viewport without blurring text.
    /// </summary>
    public static void ApplyZoom(WebView2 view)
    {
        if (view.DeviceDpi <= 0 || view.ClientSize.Width <= 0) return;
        var cssWidth = view.ClientSize.Width * 96.0 / view.DeviceDpi;
        var zoom = Math.Clamp(cssWidth / 1600.0, 0.55, 1.0);
        if (Math.Abs(view.ZoomFactor - zoom) > 0.01)
        {
            view.ZoomFactor = zoom;
            Log.Write($"zoom set: dpi={view.DeviceDpi}, client={view.ClientSize.Width}, " +
                      $"css={cssWidth:F0}, zoom={zoom:F2}");
        }
    }

    public static void ApplySettings(CoreWebView2? core, Settings settings)
    {
        if (core == null) return;
        var poll = Math.Clamp(settings.PollSeconds, 5, 60);
        var js = string.Format(CultureInfo.InvariantCulture,
            "(function(){{var f=window.livelyPropertyListener;if(!f)return;" +
            "f('pollInterval',{0});f('showSignals',{1});f('showOrbits',{2});}})();",
            poll,
            settings.ShowSignals ? "true" : "false",
            settings.ShowOrbits ? "true" : "false");
        _ = core.ExecuteScriptAsync(js);
    }

    public static void Pause(CoreWebView2? core, bool paused)
    {
        if (core == null) return;
        _ = core.ExecuteScriptAsync(paused
            ? "window.DSN_NATIVE&&window.DSN_NATIVE.pause();"
            : "window.DSN_NATIVE&&window.DSN_NATIVE.resume();");
    }
}
