using System.Text;
using Microsoft.Web.WebView2.Core;

namespace DSNWallpaper;

internal static class Diagnostics
{
    public static void Run()
    {
        var sb = new StringBuilder();
        try
        {
            sb.AppendLine(DesktopHost.DescribeHierarchy());
            sb.AppendLine($"Exe: {Environment.ProcessPath}");
            sb.AppendLine($"WwwRoot: {Paths.WwwRoot} (exists={Directory.Exists(Paths.WwwRoot)})");
            sb.AppendLine($"Screen primary: {Screen.PrimaryScreen?.Bounds}");
            sb.AppendLine($"Screen count: {Screen.AllScreens.Length}");
            try
            {
                sb.AppendLine($"WebView2 runtime: {CoreWebView2Environment.GetAvailableBrowserVersionString()}");
            }
            catch (Exception ex)
            {
                sb.AppendLine($"WebView2 runtime: {ex.Message}");
            }
            sb.AppendLine($"Fullscreen app: {NativeMethods.IsFullscreenApp()}");
            sb.AppendLine($"Autostart: {Autostart.IsEnabled()}");
        }
        catch (Exception ex)
        {
            sb.AppendLine("Diagnostics failed: " + ex);
        }

        File.WriteAllText(Paths.DiagReportPath, sb.ToString());
        Log.Write("Diagnostics written to " + Paths.DiagReportPath);
    }
}
