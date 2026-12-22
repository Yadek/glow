using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Glow;
using Glow.Update;

// The fixture assembly has a fixed version. Run a second time with
// -p:Version=1.2.1-beta.1 -- preview to exercise same-version upgrades.
bool preview = args.Contains("preview");
Check(BuildInfo.AutoUpdateCheckEnabled == !preview, "Wrong startup policy.");
Check(Updater.CurrentVersion == new Version(1, 2, 1), "Unexpected fixture version.");

byte[] sample = Encoding.UTF8.GetBytes("test content only");
string digest = "sha256:" + Convert.ToHexString(SHA256.HashData(sample)).ToLowerInvariant();
string Release(string version)
{
    string name = $"Glow-Setup-{version}.exe";
    string url = $"https://github.com/Yadek/glow/releases/download/v{version}/{name}";
    return JsonSerializer.Serialize(new
    {
        tag_name = $"v{version}",
        assets = new[] { new { name, browser_download_url = url, digest } }
    });
}

async Task<Updater.UpdateInfo?> Query(string json, HttpStatusCode status = HttpStatusCode.OK)
{
    using var client = new HttpClient(new Reply(new StringContent(json), status));
    return await Updater.CheckAsync(client);
}

Check(await Query(Release("1.2.0")) is null, "Offered a downgrade.");
Check((await Query(Release("1.2.1")) is not null) == preview, "Same-version release policy.");
string newer = Release("1.2.2");
var update = await Query(newer) ?? throw new Exception("Missing upgrade.");
Check(update.Digest == digest && update.Tag == "v1.2.2", "Release metadata changed.");

await ExpectFailure<HttpRequestException>(() => Query("", HttpStatusCode.Forbidden));
await ExpectFailure<JsonException>(() => Query("invalid JSON"));
await ExpectFailure<InvalidDataException>(() => Query(Release("beta")));
await ExpectFailure<InvalidDataException>(() => Query("""{"tag_name":"v1.2.2","assets":[]}"""));
await ExpectFailure<InvalidDataException>(() => Query(newer.Replace("github.com", "example.org")));
await ExpectFailure<InvalidDataException>(() => Query(newer.Replace("Glow-Setup", "Glow-Portable")));

var folder = Directory.CreateTempSubdirectory("glow-updates-");
try
{
    async Task Download(Updater.UpdateInfo info, byte[] data, bool success, HttpStatusCode status = HttpStatusCode.OK)
    {
        using var client = new HttpClient(new Reply(new ByteArrayContent(data), status));
        var path = await Updater.DownloadAsync(info, client, folder.FullName);
        Check((path is not null) == success, "Wrong download result.");
        if (path is not null)
        {
            Check(Path.GetDirectoryName(path) == folder.FullName && Path.GetExtension(path) == ".exe",
                "Unexpected download location.");
            Check(File.ReadAllBytes(path).SequenceEqual(sample), "Downloaded bytes changed.");
            File.Delete(path);
        }
        Check(!folder.EnumerateFiles().Any(), "Leaked a partial download.");
    }

    await Download(update with { Tag = "invalid/tag" }, sample, true);
    await Download(update with { Digest = null }, sample, true);
    await Download(update, [1, 2, 3], false);
    await Download(update with { Digest = null }, [], false);
    await Download(update, sample, false, HttpStatusCode.NotFound);
}
finally
{
    folder.Delete(recursive: true);
}
Console.WriteLine($"Offline update checks passed ({(preview ? "prerelease" : "stable")}).");

static void Check(bool success, string reason)
{
    if (!success) throw new Exception(reason);
}

static async Task ExpectFailure<T>(Func<Task> action) where T : Exception
{
    try { await action(); }
    catch (T) { return; }
    throw new Exception($"Expected {typeof(T).Name}.");
}

// All requests stop here. No sockets, GitHub access or process launch.
sealed class Reply(HttpContent content, HttpStatusCode status) : HttpMessageHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        => Task.FromResult(new HttpResponseMessage(status) { Content = content });
}
