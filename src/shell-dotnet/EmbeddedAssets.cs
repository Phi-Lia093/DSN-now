using System.IO.Compression;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;

namespace DSNWallpaper;

internal static class EmbeddedAssets
{
    private const string ResourceName = "DSNWallpaper.wwwroot.zip";
    private static readonly object Gate = new();

    /// <summary>
    /// Extract the embedded wwwroot zip to %LOCALAPPDATA%\DSNWallpaper\web.
    /// The exe is the only required file; no external wwwroot folder is used.
    /// </summary>
    public static string EnsureExtracted()
    {
        var target = Paths.WwwRoot;
        var assembly = Assembly.GetExecutingAssembly();
        using var resource = assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException("Embedded wwwroot.zip is missing from the executable.");

        using var sha = SHA256.Create();
        var hash = Convert.ToHexString(sha.ComputeHash(resource)).ToLowerInvariant()[..16];
        resource.Position = 0;

        var marker = Path.Combine(target, ".version");
        if (File.Exists(marker) && File.ReadAllText(marker).Trim() == hash
            && File.Exists(Path.Combine(target, "index.html")))
        {
            return target;
        }

        lock (Gate)
        {
            if (File.Exists(marker) && File.ReadAllText(marker).Trim() == hash
                && File.Exists(Path.Combine(target, "index.html")))
            {
                return target;
            }

            var tmp = Path.Combine(Paths.DataDir, "web.tmp-" + Environment.ProcessId);
            if (Directory.Exists(tmp)) Directory.Delete(tmp, true);
            Directory.CreateDirectory(tmp);

            using (var archive = new ZipArchive(resource, ZipArchiveMode.Read, leaveOpen: true))
            {
                foreach (var entry in archive.Entries)
                {
                    if (string.IsNullOrEmpty(entry.Name)) continue;
                    var dest = Path.Combine(tmp, entry.FullName);
                    Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
                    entry.ExtractToFile(dest, overwrite: true);
                }
            }

            try
            {
                if (Directory.Exists(target)) Directory.Delete(target, true);
                Directory.Move(tmp, target);
            }
            catch (IOException)
            {
                // Another instance may be extracting at the same time; use its copy.
                if (!File.Exists(Path.Combine(target, "index.html"))) throw;
            }
            catch (UnauthorizedAccessException)
            {
                if (!File.Exists(Path.Combine(target, "index.html"))) throw;
            }

            File.WriteAllText(Path.Combine(target, ".version"), hash, Encoding.UTF8);
            return target;
        }
    }
}
