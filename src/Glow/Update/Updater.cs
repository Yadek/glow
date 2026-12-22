using System.Diagnostics;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.Json;

namespace Glow.Update;

public static class Updater
{
    private const string LatestReleaseApi = "https://api.github.com/repos/Yadek/glow/releases/latest";
    private const string ReleaseDownloads = "https://github.com/Yadek/glow/releases/download/";

    public sealed record UpdateInfo(Version Version, string Tag, string InstallerUrl)
    {
        public string? Digest { get; init; }
    }

    public static Version CurrentVersion =>
        Normalize(typeof(Updater).Assembly.GetName().Version ?? new Version(0, 0, 0));

    // Only a successful check with no newer stable build returns null. A failed
    // request or incomplete release must not produce an "up to date" message.
    public static async Task<UpdateInfo?> CheckAsync()
    {
        using var http = CreateClient(TimeSpan.FromSeconds(15));
        return await CheckAsync(http).ConfigureAwait(false);
    }

    internal static async Task<UpdateInfo?> CheckAsync(HttpClient http)
    {
        string json = await http.GetStringAsync(LatestReleaseApi).ConfigureAwait(false);
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        string? tag = root.GetProperty("tag_name").GetString();
        if (string.IsNullOrEmpty(tag) || !Version.TryParse(tag.TrimStart('v', 'V'), out var version))
            throw new InvalidDataException("Invalid release version.");

        var latest = Normalize(version);
        // A manual check from a beta can pick up the final build of the same version.
        if (latest < CurrentVersion || (latest == CurrentVersion && !BuildInfo.IsPrerelease))
            return null;

        string file = $"Glow-Setup-{version}.exe";
        string expectedUrl = $"{ReleaseDownloads}{tag}/{file}";
        foreach (var asset in root.GetProperty("assets").EnumerateArray())
        {
            if (asset.GetProperty("name").GetString() != file ||
                asset.GetProperty("browser_download_url").GetString() != expectedUrl)
                continue;

            return new UpdateInfo(latest, tag, expectedUrl)
            {
                Digest = asset.TryGetProperty("digest", out var digest) ? digest.GetString() : null
            };
        }
        throw new InvalidDataException("The release has no matching Glow installer.");
    }

    // Stream to a new local file. No part of the path comes from release metadata.
    public static async Task<string?> DownloadAsync(UpdateInfo info)
    {
        using var http = CreateClient(TimeSpan.FromMinutes(5));
        return await DownloadAsync(info, http).ConfigureAwait(false);
    }

    internal static async Task<string?> DownloadAsync(UpdateInfo info, HttpClient http, string? directory = null)
    {
        string? created = null;
        try
        {
            using var timeout = new CancellationTokenSource(http.Timeout);
            using var source = await http.GetStreamAsync(info.InstallerUrl, timeout.Token).ConfigureAwait(false);
            string path = Path.Combine(directory ?? Path.GetTempPath(), $"Glow-Setup-{Guid.NewGuid():N}.exe");
            await using var target = new FileStream(path, FileMode.CreateNew, FileAccess.ReadWrite,
                FileShare.None, 81920, FileOptions.Asynchronous | FileOptions.SequentialScan);
            created = path;
            await source.CopyToAsync(target, timeout.Token).ConfigureAwait(false);
            if (target.Length == 0) throw new InvalidDataException("Empty installer.");

            // Older releases may omit the digest. Verify it whenever GitHub supplies one.
            if (info.Digest is not null)
            {
                target.Position = 0;
                byte[] hash = await SHA256.HashDataAsync(target, timeout.Token).ConfigureAwait(false);
                if (!info.Digest.Equals($"sha256:{Convert.ToHexString(hash)}", StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("Installer checksum mismatch.");
            }
            return path;
        }
        catch (Exception e) when (e is IOException or HttpRequestException or OperationCanceledException
            or UnauthorizedAccessException or InvalidDataException or CryptographicException)
        {
            if (created is not null)
            {
                try { File.Delete(created); }
                catch (Exception cleanup) when (cleanup is IOException or UnauthorizedAccessException) { }
            }
            return null;
        }
    }

    // UAC cancellation or failure to start leaves the decision to exit with TrayContext.
    public static void LaunchInstaller(string installerPath)
    {
        using var process = Process.Start(new ProcessStartInfo
        {
            FileName = installerPath,
            Arguments = "/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /GLOWUPDATE=1",
            UseShellExecute = true,
        }) ?? throw new InvalidOperationException("Could not start Glow Setup.");
    }

    private static HttpClient CreateClient(TimeSpan timeout)
    {
        var http = new HttpClient { Timeout = timeout };
        http.DefaultRequestHeaders.UserAgent.ParseAdd("Glow-Updater");
        http.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
        return http;
    }

    private static Version Normalize(Version v) => new(v.Major, v.Minor, v.Build < 0 ? 0 : v.Build);
}
