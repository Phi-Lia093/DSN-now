using System.Text;

namespace DSNWallpaper;

internal enum AttachStrategy
{
    None,
    WorkerW,
    ProgmanLayer,
    BottomOverlay,
}

internal readonly record struct AttachResult(AttachStrategy Strategy, IntPtr Parent, IntPtr ZOrder);

internal static class DesktopHost
{
    public static IntPtr Progman => NativeMethods.FindWindow("Progman", null);

    public static IntPtr DefView(IntPtr progman) =>
        NativeMethods.FindWindowEx(progman, IntPtr.Zero, "SHELLDLL_DefView", null);

    public static IntPtr FindWorkerWithDefView()
    {
        var result = IntPtr.Zero;
        NativeMethods.EnumWindows((hWnd, _) =>
        {
            if (NativeMethods.ClassNameOf(hWnd) == "WorkerW" &&
                NativeMethods.FindWindowEx(hWnd, IntPtr.Zero, "SHELLDLL_DefView", null) != IntPtr.Zero)
            {
                result = hWnd;
                return false;
            }
            return true;
        }, IntPtr.Zero);
        return result;
    }

    public static AttachResult Attach(IntPtr hWnd, Rectangle bounds)
    {
        var progman = Progman;
        if (progman != IntPtr.Zero)
        {
            // Ask Explorer to spawn the wallpaper WorkerW (classic Lively-style route).
            NativeMethods.SendMessageTimeout(progman, NativeMethods.WM_SPAWN_WORKER,
                IntPtr.Zero, IntPtr.Zero, 0, 1000, out _);
        }

        var worker = FindWorkerWithDefView();
        var wallpaperWorker = IntPtr.Zero;
        if (worker != IntPtr.Zero)
        {
            // Classic Lively route: the *next* WorkerW after the one that hosts
            // SHELLDLL_DefView is the wallpaper layer that can host children.
            wallpaperWorker = NativeMethods.FindWindowEx(IntPtr.Zero, worker, "WorkerW", null);
        }
        if (wallpaperWorker == IntPtr.Zero && progman != IntPtr.Zero)
        {
            // Windows 10 22H2 on this machine keeps a WorkerW child under Progman.
            wallpaperWorker = NativeMethods.FindWindowEx(progman, IntPtr.Zero, "WorkerW", null);
        }
        if (wallpaperWorker != IntPtr.Zero)
        {
            return ParentAsChild(hWnd, wallpaperWorker, bounds, AttachStrategy.WorkerW, IntPtr.Zero);
        }

        if (worker != IntPtr.Zero)
        {
            return ParentAsChild(hWnd, worker, bounds, AttachStrategy.WorkerW, IntPtr.Zero);
        }

        if (progman != IntPtr.Zero)
        {
            var defView = DefView(progman);
            if (defView != IntPtr.Zero)
            {
                // Fallback used on this machine: DefView lives directly under Progman.
                // Being Progman's child and *below* DefView keeps the wallpaper behind icons.
                return ParentAsChild(hWnd, progman, bounds, AttachStrategy.ProgmanLayer, defView);
            }
        }

        // Last resort: a bottom-most top-level window. Visible, but "Show desktop" may hide it.
        NativeMethods.SetParent(hWnd, IntPtr.Zero);
        long style = NativeMethods.GetStyle(hWnd);
        style &= ~(NativeMethods.WS_CHILD | NativeMethods.WS_CAPTION);
        style |= NativeMethods.WS_POPUP;
        NativeMethods.SetStyle(hWnd, style);
        NativeMethods.SetWindowPos(hWnd, NativeMethods.HWND_BOTTOM,
            bounds.X, bounds.Y, bounds.Width, bounds.Height,
            NativeMethods.SWP_NOACTIVATE | NativeMethods.SWP_SHOWWINDOW | NativeMethods.SWP_FRAMECHANGED);
        NativeMethods.ShowWindow(hWnd, NativeMethods.SW_SHOW);
        Log.Write($"Attach: bottom overlay, hwnd=0x{hWnd.ToInt64():X}, bounds={bounds}");
        return new AttachResult(AttachStrategy.BottomOverlay, IntPtr.Zero, NativeMethods.HWND_BOTTOM);
    }

    private static AttachResult ParentAsChild(IntPtr hWnd, IntPtr parent, Rectangle bounds,
        AttachStrategy strategy, IntPtr zOrder)
    {
        NativeMethods.SetParent(hWnd, parent);

        long style = NativeMethods.GetStyle(hWnd);
        style &= ~(NativeMethods.WS_POPUP | NativeMethods.WS_CAPTION | NativeMethods.WS_THICKFRAME |
                   NativeMethods.WS_SYSMENU | NativeMethods.WS_MINIMIZEBOX | NativeMethods.WS_MAXIMIZEBOX);
        style |= NativeMethods.WS_CHILD;
        NativeMethods.SetStyle(hWnd, style);

        long exStyle = NativeMethods.GetExStyle(hWnd);
        exStyle |= NativeMethods.WS_EX_NOACTIVATE | NativeMethods.WS_EX_TOOLWINDOW;
        NativeMethods.SetExStyle(hWnd, exStyle);

        NativeMethods.SetWindowPos(hWnd, zOrder, bounds.X, bounds.Y, bounds.Width, bounds.Height,
            NativeMethods.SWP_NOACTIVATE | NativeMethods.SWP_SHOWWINDOW | NativeMethods.SWP_FRAMECHANGED);
        NativeMethods.ShowWindow(hWnd, NativeMethods.SW_SHOW);

        Log.Write($"Attach: {strategy}, hwnd=0x{hWnd.ToInt64():X}, parent=0x{parent.ToInt64():X}, " +
                  $"z=0x{zOrder.ToInt64():X}, bounds={bounds}");
        return new AttachResult(strategy, parent, zOrder);
    }

    public static bool IsAttached(IntPtr hWnd, AttachStrategy strategy, out IntPtr parent)
    {
        parent = NativeMethods.GetParent(hWnd);
        if (!NativeMethods.IsWindow(hWnd)) return false;
        if (strategy == AttachStrategy.BottomOverlay) return true;
        return parent != IntPtr.Zero && NativeMethods.IsWindow(parent);
    }

    public static void EnsureBounds(IntPtr hWnd, Rectangle bounds)
    {
        if (hWnd == IntPtr.Zero || !NativeMethods.IsWindow(hWnd)) return;
        NativeMethods.SetWindowPos(hWnd, IntPtr.Zero, bounds.X, bounds.Y, bounds.Width, bounds.Height,
            NativeMethods.SWP_NOACTIVATE | NativeMethods.SWP_NOZORDER);
    }

    public static string DescribeHierarchy()
    {
        var sb = new StringBuilder();
        sb.AppendLine($"OS: {Environment.OSVersion}");
        sb.AppendLine($"Screen: {Screen.PrimaryScreen?.Bounds}");
        sb.AppendLine($"Progman: 0x{Progman.ToInt64():X}");

        var progman = Progman;
        var defView = DefView(progman);
        sb.AppendLine($"SHELLDLL_DefView: 0x{defView.ToInt64():X}");

        sb.AppendLine("Top-level WorkerW / Progman windows:");
        NativeMethods.EnumWindows((hWnd, _) =>
        {
            var cls = NativeMethods.ClassNameOf(hWnd);
            if (cls is "WorkerW" or "Progman" or "SHELLDLL_DefView")
            {
                NativeMethods.GetWindowRect(hWnd, out var rect);
                var hasDefView = NativeMethods.FindWindowEx(hWnd, IntPtr.Zero, "SHELLDLL_DefView", null);
                sb.AppendLine($"  0x{hWnd.ToInt64():X} {cls,-16} visible={NativeMethods.IsWindowVisible(hWnd),-5} " +
                              $"parent=0x{NativeMethods.GetParent(hWnd).ToInt64():X} " +
                              $"defview=0x{hasDefView.ToInt64():X} rect={rect.Left},{rect.Top},{rect.Width}x{rect.Height}");
            }
            return true;
        }, IntPtr.Zero);

        var worker = FindWorkerWithDefView();
        sb.AppendLine($"Selected WorkerW: 0x{worker.ToInt64():X}");
        return sb.ToString();
    }
}
