using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Json;
using BlessedLine.Core;

namespace BlessedLine.Desktop;

/// <summary>Finds a newer signed release on GitHub and downloads only the package it needs, when the user agrees.</summary>
internal sealed class AppUpdater : IDisposable
{
    // Public half of the release signing key. The private half never enters the repository or GitHub.
    private const string PublicKey =
        "MFkwEwYHKoZIzj0CAQYIKoZIzj0DAQcDQgAErOh6mqGc6Qw28CXxv1cXfkQZxVqbgbH6HOnK9T/k/6BVnM+sjSp5TsA9qxSQXvR2mGv2BsQHnN2xNits11SfzA==";
    private const string Feed = "https://api.github.com/repos/ugrqn/Blessed-Line-Net/releases?per_page=5";
    private const string FeedOverride = "BLESSEDLINE_UPDATE_FEED";
    private const int MaximumFeedBytes = 4 * 1024 * 1024;

    internal sealed record Offer(UpdateManifest Manifest, UpdateFile[] Changed, UpdatePackage Package, Uri Address);

    private readonly HttpClient _http = new() { Timeout = TimeSpan.FromMinutes(10) };
    internal static string Root { get; } = AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar);
    internal static string Version { get; } = typeof(AppUpdater).Assembly.GetName().Version!.ToString(3);
    internal Offer? Available { get; private set; }
    internal bool Busy { get; private set; }

    internal AppUpdater() => _http.DefaultRequestHeaders.UserAgent.ParseAdd($"BlessedLine/{Version}");

    internal async Task<Offer?> CheckAsync()
    {
        if (Busy) return Available;
        Busy = true;
        try
        {
            var runtime = RuntimeInformation.ProcessArchitecture == Architecture.X86 ? "win-x86" : "win-x64";
            using var releases = JsonDocument.Parse(await ReadAsync(FeedAddress(), MaximumFeedBytes));
            foreach (var release in releases.RootElement.EnumerateArray())
            {
                var assets = release.GetProperty("assets").EnumerateArray()
                    .ToDictionary(asset => asset.GetProperty("name").GetString()!, asset => new Uri(asset.GetProperty("browser_download_url").GetString()!));
                var name = $"update-{runtime}.json";
                if (!assets.TryGetValue(name, out var content) || !assets.TryGetValue(name + ".sig", out var signature)) continue;
                var manifest = UpdateManifest.Read(await ReadAsync(content, UpdateManifest.MaximumBytes), await ReadAsync(signature, 1024), PublicKey, runtime);
                if (!manifest.IsNewerThan(Version)) return Available = null;
                var changed = await Task.Run(() => manifest.Changed(Root));
                var package = manifest.PackageFor(changed);
                if (!assets.TryGetValue(package.Name, out var address)) throw new InvalidDataException("Update package is missing.");
                return Available = new(manifest, changed, package, address);
            }
            return Available = null;
        }
        finally { Busy = false; }
    }

    /// <summary>Downloads and verifies the package, then leaves the new files staged in the program folder.</summary>
    internal async Task DownloadAsync(Offer offer, Action<double> progress)
    {
        if (Busy) throw new InvalidOperationException();
        Busy = true;
        var temporary = Path.GetTempFileName();
        try
        {
            CheckAddress(offer.Address);
            // Fail before spending the user's quota when the folder needs administrator rights.
            await Task.Run(() => { UpdateInstaller.Clean(Root); Directory.CreateDirectory(Path.Combine(Root, ".update")); });
            await using var file = new FileStream(temporary, FileMode.Create, FileAccess.ReadWrite, FileShare.None);
            using var response = await _http.GetAsync(offer.Address, HttpCompletionOption.ResponseHeadersRead);
            response.EnsureSuccessStatusCode();
            await using var source = await response.Content.ReadAsStreamAsync();
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            var buffer = new byte[81920];
            long total = 0;
            for (int count; (count = await source.ReadAsync(buffer)) > 0;)
            {
                total += count;
                if (total > offer.Package.Size) throw new InvalidDataException("Update package is larger than announced.");
                hash.AppendData(buffer, 0, count);
                await file.WriteAsync(buffer.AsMemory(0, count));
                progress((double)total / offer.Package.Size);
            }
            if (!Convert.ToHexString(hash.GetHashAndReset()).Equals(offer.Package.Sha256, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Update package is damaged.");
            file.Position = 0;
            await Task.Run(() => UpdateInstaller.Stage(Root, file, offer.Changed));
        }
        finally
        {
            Busy = false;
            try { File.Delete(temporary); } catch (IOException ex) { Debug.WriteLine(ex); }
        }
    }

    internal static bool IsExpected(Exception ex) => ex is HttpRequestException or IOException or InvalidDataException or
        OperationCanceledException or UnauthorizedAccessException or JsonException or KeyNotFoundException or
        CryptographicException or InvalidOperationException or ArgumentException or FormatException;

    private async Task<byte[]> ReadAsync(Uri address, int limit)
    {
        CheckAddress(address);
        using var response = await _http.GetAsync(address, HttpCompletionOption.ResponseHeadersRead);
        response.EnsureSuccessStatusCode();
        await using var source = await response.Content.ReadAsStreamAsync();
        using var content = new MemoryStream();
        var buffer = new byte[16384];
        for (int count; (count = await source.ReadAsync(buffer)) > 0;)
        {
            if (content.Length + count > limit) throw new InvalidDataException("Update response is too large.");
            content.Write(buffer, 0, count);
        }
        return content.ToArray();
    }

    // A local test feed is allowed; its releases still need the real signature.
    private static Uri FeedAddress() =>
        Uri.TryCreate(Environment.GetEnvironmentVariable(FeedOverride), UriKind.Absolute, out var local) && local.IsLoopback ? local : new(Feed);

    private static void CheckAddress(Uri address)
    {
        if (address.Scheme != Uri.UriSchemeHttps && !address.IsLoopback) throw new InvalidDataException("Update address is not secure.");
    }

    public void Dispose() => _http.Dispose();
}
