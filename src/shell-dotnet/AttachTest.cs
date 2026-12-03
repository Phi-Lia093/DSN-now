using System.Text;

namespace DSNWallpaper;

internal static class AttachTest
{
    public static void Run()
    {
        var bounds = Screen.PrimaryScreen?.Bounds ?? new Rectangle(0, 0, 1920, 1080);
        var sb = new StringBuilder();

        using var form = new Form
        {
            FormBorderStyle = FormBorderStyle.None,
            ShowInTaskbar = false,
            StartPosition = FormStartPosition.Manual,
            Location = new Point(-20000, -20000),
            Size = bounds.Size,
            BackColor = Color.FromArgb(8, 12, 18),
            Text = "DSN Attach Test",
        };
        var label = new Label
        {
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleCenter,
            ForeColor = Color.FromArgb(220, 235, 250),
            BackColor = Color.Transparent,
            Font = new Font("Segoe UI", 28f, FontStyle.Regular),
            Text = "DSN NOW · ATTACH TEST\r\n\r\nIf you can read this on the desktop,\r\n" +
                   "the wallpaper layer is working.",
        };
        var panel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.FromArgb(8, 12, 18),
        };
        panel.Controls.Add(label);
        form.Controls.Add(panel);
        form.Show();
        Application.DoEvents();

        var result = DesktopHost.Attach(form.Handle, bounds);
        sb.AppendLine($"Strategy: {result.Strategy}");
        sb.AppendLine($"Parent: 0x{result.Parent.ToInt64():X}");
        sb.AppendLine($"ZOrder: 0x{result.ZOrder.ToInt64():X}");
        sb.AppendLine($"Form handle: 0x{form.Handle.ToInt64():X}");
        sb.AppendLine($"Form style: 0x{NativeMethods.GetStyle(form.Handle):X}");
        sb.AppendLine($"Form exstyle: 0x{NativeMethods.GetExStyle(form.Handle):X}");
        sb.AppendLine($"Form visible: {NativeMethods.IsWindowVisible(form.Handle)}");
        NativeMethods.GetWindowRect(form.Handle, out var rect);
        sb.AppendLine($"Window rect: {rect.Left},{rect.Top} {rect.Width}x{rect.Height}");
        sb.AppendLine($"Screen bounds: {bounds}");
        sb.AppendLine("Sibling z-order under parent:");
        var sibling = NativeMethods.FindWindowEx(result.Parent, IntPtr.Zero, null, null);
        var guard = 0;
        while (sibling != IntPtr.Zero && guard++ < 20)
        {
            NativeMethods.GetWindowRect(sibling, out var sr);
            sb.AppendLine($"  0x{sibling.ToInt64():X} {NativeMethods.ClassNameOf(sibling),-16} " +
                          $"visible={NativeMethods.IsWindowVisible(sibling)} rect={sr.Left},{sr.Top},{sr.Width}x{sr.Height}");
            sibling = NativeMethods.FindWindowEx(result.Parent, sibling, null, null);
        }
        sb.AppendLine();
        sb.AppendLine(DesktopHost.DescribeHierarchy());

        var until = DateTime.UtcNow.AddSeconds(2);
        while (DateTime.UtcNow < until)
        {
            Application.DoEvents();
            Thread.Sleep(40);
        }

        var toggled = ToggleDesktop();
        Thread.Sleep(900);

        try
        {
            using var bitmap = new Bitmap(bounds.Width, bounds.Height);
            using var graphics = Graphics.FromImage(bitmap);
            graphics.CopyFromScreen(bounds.Location, Point.Empty, bounds.Size);
            bitmap.Save(Paths.DiagScreenshotPath);
            sb.AppendLine($"Screenshot: {Paths.DiagScreenshotPath} (desktop toggled={toggled})");
        }
        catch (Exception ex)
        {
            sb.AppendLine($"Screenshot failed: {ex.Message}");
        }

        if (toggled)
        {
            ToggleDesktop();
            Thread.Sleep(300);
        }

        File.WriteAllText(Paths.DiagReportPath, sb.ToString());
        Log.Write("Attach test finished");
        form.Dispose();
    }

    private static bool ToggleDesktop()
    {
        try
        {
            NativeMethods.keybd_event(NativeMethods.VK_LWIN, 0, 0, UIntPtr.Zero);
            NativeMethods.keybd_event(NativeMethods.VK_D, 0, 0, UIntPtr.Zero);
            NativeMethods.keybd_event(NativeMethods.VK_D, 0, NativeMethods.KEYEVENTF_KEYUP, UIntPtr.Zero);
            NativeMethods.keybd_event(NativeMethods.VK_LWIN, 0, NativeMethods.KEYEVENTF_KEYUP, UIntPtr.Zero);
            return true;
        }
        catch (Exception ex)
        {
            Log.Write("ToggleDesktop failed: " + ex.Message);
            return false;
        }
    }
}
