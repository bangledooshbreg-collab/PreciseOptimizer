using System.Diagnostics;
using System.Net.Http;
using System.Text.Json;

namespace PreciseOptimizer;

internal sealed record UpdateInfo(string Version, string DownloadUrl, string? ReleaseNotes);

internal static class UpdateChecker
{
    private static readonly HttpClient Http = CreateClient();

    private static HttpClient CreateClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd($"{UpdateSettings.ProductName}/{AppVersion.Display}");
        client.DefaultRequestHeaders.Accept.ParseAdd("application/json");
        return client;
    }

    public static bool ShouldCheck(string[] args) =>
        !args.Contains("--no-update", StringComparer.OrdinalIgnoreCase)
        && !IsDebugBuild();

    public static async Task<UpdateInfo?> CheckForUpdateAsync(CancellationToken ct = default)
    {
        if (!string.IsNullOrWhiteSpace(UpdateSettings.ManifestUrl))
        {
            var manifest = await TryManifestAsync(UpdateSettings.ManifestUrl, ct);
            if (manifest != null) return manifest;
        }

        return await TryGitHubReleaseAsync(ct);
    }

    private static async Task<UpdateInfo?> TryManifestAsync(string url, CancellationToken ct)
    {
        try
        {
            await using var stream = await Http.GetStreamAsync(url, ct);
            using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
            var root = doc.RootElement;
            var version = root.GetProperty("version").GetString();
            var download = root.GetProperty("downloadUrl").GetString();
            if (string.IsNullOrWhiteSpace(version) || string.IsNullOrWhiteSpace(download)) return null;
            if (!IsNewer(version)) return null;
            var notes = root.TryGetProperty("releaseNotes", out var n) ? n.GetString() : null;
            return new UpdateInfo(version, download, notes);
        }
        catch
        {
            return null;
        }
    }

    private static async Task<UpdateInfo?> TryGitHubReleaseAsync(CancellationToken ct)
    {
        try
        {
            var url = $"https://api.github.com/repos/{UpdateSettings.GitHubRepo}/releases/latest";
            using var response = await Http.GetAsync(url, ct);
            if (!response.IsSuccessStatusCode) return null;

            await using var stream = await response.Content.ReadAsStreamAsync(ct);
            using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
            var root = doc.RootElement;

            var tag = root.GetProperty("tag_name").GetString()?.TrimStart('v', 'V');
            if (string.IsNullOrWhiteSpace(tag) || !IsNewer(tag)) return null;

            string? downloadUrl = null;
            if (root.TryGetProperty("assets", out var assets))
            {
                foreach (var asset in assets.EnumerateArray())
                {
                    var name = asset.GetProperty("name").GetString();
                    if (string.Equals(name, UpdateSettings.SetupAssetName, StringComparison.OrdinalIgnoreCase))
                    {
                        downloadUrl = asset.GetProperty("browser_download_url").GetString();
                        break;
                    }
                }
            }

            downloadUrl ??= root.TryGetProperty("html_url", out var html) ? html.GetString() : null;
            if (string.IsNullOrWhiteSpace(downloadUrl)) return null;

            var notes = root.TryGetProperty("body", out var body) ? body.GetString() : null;
            return new UpdateInfo(tag, downloadUrl, notes);
        }
        catch
        {
            return null;
        }
    }

    public static async Task DownloadAndInstallAsync(UpdateInfo update, IProgress<int>? progress, CancellationToken ct = default)
    {
        var target = Path.Combine(Path.GetTempPath(), UpdateSettings.SetupAssetName);
        if (File.Exists(target))
        {
            try { File.Delete(target); } catch { /* best effort */ }
        }

        using (var response = await Http.GetAsync(update.DownloadUrl, HttpCompletionOption.ResponseHeadersRead, ct))
        {
            response.EnsureSuccessStatusCode();
            var total = response.Content.Headers.ContentLength ?? -1;
            await using var input = await response.Content.ReadAsStreamAsync(ct);
            await using var output = File.Create(target);

            var buffer = new byte[81920];
            long read = 0;
            int count;
            while ((count = await input.ReadAsync(buffer, ct)) > 0)
            {
                await output.WriteAsync(buffer.AsMemory(0, count), ct);
                read += count;
                if (total > 0)
                    progress?.Report((int)(read * 100 / total));
            }
        }

        var psi = new ProcessStartInfo
        {
            FileName = target,
            Arguments = "/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /CLOSEAPPLICATIONS",
            UseShellExecute = true,
        };
        Process.Start(psi);
        Application.Exit();
    }

    private static bool IsNewer(string remoteVersion)
    {
        if (!Version.TryParse(NormalizeVersion(remoteVersion), out var remote)) return false;
        var local = AppVersion.Current;
        return remote > new Version(local.Major, local.Minor, local.Build, 0);
    }

    private static string NormalizeVersion(string v)
    {
        v = v.Trim();
        const string prefix = "optimizer-v";
        if (v.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            v = v[prefix.Length..];
        v = v.TrimStart('v', 'V');

        var parts = v.Split('-', '+')[0].Split('.');
        return parts.Length switch
        {
            1 => $"{parts[0]}.0.0",
            2 => $"{parts[0]}.{parts[1]}.0",
            _ => string.Join('.', parts.Take(3)),
        };
    }

    private static bool IsDebugBuild()
    {
#if DEBUG
        return true;
#else
        return false;
#endif
    }
}
