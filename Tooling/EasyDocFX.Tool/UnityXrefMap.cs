namespace EasyDocFX.Tool;

/// <summary>
/// Links Unity types to the Unity Scripting Reference. Unity publishes no xref map, so this uses the one the
/// UnityXrefMaps project builds for each Unity version. It is about 30 MB, so it is downloaded once per Unity
/// version and user and refreshed after <see cref="k_MaxAge"/>. A missing map only costs the links: without a
/// network the build goes on with a stale map, or with none and a warning.
/// </summary>
internal static class UnityXrefMap
{
    private const string k_UrlFormat = "https://normanderwan.github.io/UnityXrefMaps/{0}/xrefmap.yml";
    private static readonly TimeSpan k_MaxAge = TimeSpan.FromDays(30);
    private static readonly TimeSpan k_Timeout = TimeSpan.FromMinutes(3);
    private const string k_FileName = "xrefmap.yml";
    private static readonly string s_CacheFolder = Path.Combine(DocfxHost.UserDataFolder, "xrefmaps", "unity");

    /// <summary>The Unity versions (major.minor) whose map is cached, fresh or not.</summary>
    public static IReadOnlyList<string> CachedVersions()
    {
        return Directory.Exists(s_CacheFolder)
            ? Directory.GetDirectories(s_CacheFolder).Where(folder => File.Exists(Path.Combine(folder, k_FileName))).Select(Path.GetFileName).OfType<string>().Order().ToList()
            : [];
    }

    /// <summary>Returns the cached map for the editor version (e.g. 6000.6.7f1), or null when none could be had.</summary>
    public static async Task<string?> GetAsync(string unityVersion, TextWriter log, Diagnostics counts)
    {
        string[] parts = unityVersion.Split('.');
        if (parts.Length < 2)
        {
            counts.Warn(log, $"Unity types won't link to the Scripting Reference: the manifest has no usable Unity version ('{unityVersion}').");
            return null;
        }

        string version = $"{parts[0]}.{parts[1]}";
        string file = Path.Combine(s_CacheFolder, version, k_FileName);
        if (File.Exists(file) && DateTime.UtcNow - File.GetLastWriteTimeUtc(file) < k_MaxAge)
        {
            return file;
        }

        string url = string.Format(k_UrlFormat, version);
        log.WriteLine($"Downloading the Unity {version} xref map from {url}");
        string download = file + ".download";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            using var client = new HttpClient { Timeout = k_Timeout };
            using (HttpResponseMessage response = await client.GetAsync(url, HttpCompletionOption.ResponseHeadersRead))
            {
                response.EnsureSuccessStatusCode();
                await using FileStream target = File.Create(download);
                await response.Content.CopyToAsync(target);
            }

            File.Move(download, file, overwrite: true);
            return file;
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or IOException)
        {
            File.Delete(download);
            if (File.Exists(file))
            {
                log.WriteLine($"Couldn't refresh the Unity xref map ({exception.Message}); using the copy from {File.GetLastWriteTime(file):d}.");
                return file;
            }

            counts.Warn(log, $"Unity types won't link to the Scripting Reference: downloading {url} failed ({exception.Message}). Check the connection, or remove the Unity entry from Cross-References.");
            return null;
        }
    }
}
