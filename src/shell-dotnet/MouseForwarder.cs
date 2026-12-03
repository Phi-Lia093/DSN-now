using System.Runtime.InteropServices;

namespace DSNWallpaper;

/// <summary>
/// Desktop wallpaper sits below SHELLDLL_DefView, so the icon layer normally
/// eats every mouse click. This low-level hook forwards clicks that land on
/// the WebView's interactive rectangles (dish buttons / target chips) and
/// swallows those clicks so Explorer does not start a desktop selection.
/// </summary>
internal sealed class MouseForwarder : IDisposable
{
    private readonly Func<WallpaperForm?> _wallpaper;
    private NativeMethods.LowLevelMouseProc? _callback;
    private IntPtr _hook;
    private bool _tracking;
    private NativeMethods.POINT _downPoint;
    private int _downTick;

    public MouseForwarder(Func<WallpaperForm?> wallpaper)
    {
        _wallpaper = wallpaper;
    }

    public void Start()
    {
        if (_hook != IntPtr.Zero) return;
        _callback = HookCallback;
        _hook = NativeMethods.SetWindowsHookEx(
            NativeMethods.WH_MOUSE_LL,
            _callback,
            NativeMethods.GetModuleHandle(null),
            0);

        if (_hook == IntPtr.Zero)
        {
            Log.Write($"Mouse hook failed: {Marshal.GetLastWin32Error()}");
        }
        else
        {
            Log.Write("Mouse forwarding hook installed");
        }
    }

    private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode < 0)
        {
            return NativeMethods.CallNextHookEx(_hook, nCode, wParam, lParam);
        }

        try
        {
            var data = Marshal.PtrToStructure<NativeMethods.MSLLHOOKSTRUCT>(lParam);
            var form = _wallpaper();
            if (form == null || !form.IsInitialized || NativeMethods.IsFullscreenApp())
            {
                return NativeMethods.CallNextHookEx(_hook, nCode, wParam, lParam);
            }

            var message = wParam.ToInt32();
            var point = new Point(data.pt.X, data.pt.Y);

            if (message == NativeMethods.WM_LBUTTONDOWN)
            {
                _tracking = false;
                if (!IsDesktopForeground()) return NativeMethods.CallNextHookEx(_hook, nCode, wParam, lParam);
                if (!(Screen.PrimaryScreen?.Bounds.Contains(point) ?? false))
                {
                    return NativeMethods.CallNextHookEx(_hook, nCode, wParam, lParam);
                }

                if (form.TryMapToCss(point, out var cssX, out var cssY) && form.HitTestCss(cssX, cssY))
                {
                    _tracking = true;
                    _downPoint = data.pt;
                    _downTick = Environment.TickCount;
                    return new IntPtr(1); // consume: no desktop rubber-band / icon focus
                }
            }
            else if (message == NativeMethods.WM_LBUTTONUP && _tracking)
            {
                _tracking = false;
                var dx = data.pt.X - _downPoint.X;
                var dy = data.pt.Y - _downPoint.Y;
                var elapsed = Environment.TickCount - _downTick;

                if (Math.Abs(dx) <= 8 && Math.Abs(dy) <= 8 && elapsed <= 800
                    && form.TryMapToCss(point, out var cssX, out var cssY))
                {
                    try
                    {
                        form.BeginInvoke(new Action(() => form.DispatchClick(cssX, cssY)));
                        Log.Write($"Forwarded click at CSS ({cssX:F0}, {cssY:F0})");
                    }
                    catch (Exception ex)
                    {
                        Log.Write("Click dispatch failed: " + ex.Message);
                    }
                }
                return new IntPtr(1);
            }
        }
        catch (Exception ex)
        {
            Log.Write("Mouse hook error: " + ex.Message);
        }

        return NativeMethods.CallNextHookEx(_hook, nCode, wParam, lParam);
    }

    private static bool IsDesktopForeground()
    {
        var foreground = NativeMethods.GetForegroundWindow();
        if (foreground == IntPtr.Zero) return false;
        var cls = NativeMethods.ClassNameOf(foreground);
        return cls is "Progman" or "WorkerW" or "SHELLDLL_DefView" or "SysListView32";
    }

    public void Dispose()
    {
        if (_hook != IntPtr.Zero)
        {
            NativeMethods.UnhookWindowsHookEx(_hook);
            _hook = IntPtr.Zero;
            Log.Write("Mouse forwarding hook removed");
        }
        _callback = null;
    }
}
