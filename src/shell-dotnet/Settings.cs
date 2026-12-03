using System.Text.Json;

namespace DSNWallpaper;

internal sealed class Settings
{
    public int PollSeconds { get; set; } = 5;
    public bool ShowSignals { get; set; } = true;
    public bool ShowOrbits { get; set; } = true;
    public bool StartWithWindows { get; set; } = false;
    public bool WallpaperEnabled { get; set; } = true;
    public bool DevTools { get; set; } = false;

    public Settings Clone() => (Settings)MemberwiseClone();

    public void Normalize()
    {
        PollSeconds = Math.Clamp(PollSeconds, 5, 60);
    }

    public static Settings Load()
    {
        try
        {
            if (File.Exists(Paths.SettingsPath))
            {
                var settings = JsonSerializer.Deserialize<Settings>(File.ReadAllText(Paths.SettingsPath));
                if (settings != null)
                {
                    settings.Normalize();
                    return settings;
                }
            }
        }
        catch (Exception ex)
        {
            Log.Write($"Settings.Load failed: {ex.Message}");
        }
        return new Settings();
    }

    public void Save()
    {
        try
        {
            Normalize();
            File.WriteAllText(Paths.SettingsPath,
                JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch (Exception ex)
        {
            Log.Write($"Settings.Save failed: {ex.Message}");
        }
    }
}
