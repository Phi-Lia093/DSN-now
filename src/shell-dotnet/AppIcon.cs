namespace DSNWallpaper;

internal static class AppIcon
{
    private static Icon? _icon;

    public static Icon Get()
    {
        if (_icon != null) return _icon;
        try
        {
            var exe = Environment.ProcessPath;
            if (!string.IsNullOrEmpty(exe))
            {
                var extracted = Icon.ExtractAssociatedIcon(exe);
                if (extracted != null)
                {
                    _icon = extracted;
                    return _icon;
                }
            }
        }
        catch
        {
            // fall through
        }
        _icon = SystemIcons.Application;
        return _icon;
    }
}
