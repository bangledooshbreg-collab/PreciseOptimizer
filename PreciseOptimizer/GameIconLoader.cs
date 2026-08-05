using System.Drawing.Drawing2D;
using System.Net.Http;

namespace PreciseOptimizer;

internal static class GameIconLoader
{
    private static readonly HttpClient Http = CreateClient();
    private static readonly Dictionary<string, Image> Cache = new();
    private static readonly HashSet<string> Loading = new();

    private static string GamesDir =>
        Path.Combine(AppContext.BaseDirectory, "Assets", "Games");

    private static HttpClient CreateClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(12) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (Windows NT 10.0; Win64; x64) PreciseOptimizer/1.0");
        return client;
    }

    public static void Load(GamePreset preset, Action<Image> onReady, Control invokeOn)
    {
        lock (Cache)
        {
            if (Cache.TryGetValue(preset.Id, out var cached))
            {
                if (!invokeOn.IsDisposed) invokeOn.BeginInvoke(() => onReady(cached));
                return;
            }
            if (!Loading.Add(preset.Id))
                return;
        }

        Task.Run(async () =>
        {
            var img = LoadLocal(preset.Id);
            img ??= await LoadRemote(preset);

            var finalImg = img != null ? PrepareSquareIcon(img, 48) : CreateFallback(preset);
            img?.Dispose();

            lock (Cache)
            {
                Cache[preset.Id] = finalImg;
                Loading.Remove(preset.Id);
            }

            if (invokeOn.IsDisposed) return;
            invokeOn.BeginInvoke(() => onReady(finalImg));
        });
    }

    private static Image? LoadLocal(string presetId)
    {
        var jpg = Path.Combine(GamesDir, $"{presetId}.jpg");
        if (File.Exists(jpg)) return LoadFile(jpg);

        var png = Path.Combine(GamesDir, $"{presetId}.png");
        if (File.Exists(png)) return LoadFile(png);

        return null;
    }

    private static Bitmap? LoadFile(string path)
    {
        try
        {
            using var fs = File.OpenRead(path);
            using var img = Image.FromStream(fs);
            return new Bitmap(img);
        }
        catch
        {
            return null;
        }
    }

    private static async Task<Image?> LoadRemote(GamePreset preset)
    {
        var urls = new List<string>();

        if (preset.SteamAppId is int appId)
        {
            urls.Add($"https://cdn.cloudflare.steamstatic.com/steam/apps/{appId}/library_600x900.jpg");
            urls.Add($"https://cdn.cloudflare.steamstatic.com/steam/apps/{appId}/logo.png");
            urls.Add($"https://cdn.cloudflare.steamstatic.com/steam/apps/{appId}/capsule_231x87.jpg");
        }

        if (preset.IconUrls != null)
            urls.AddRange(preset.IconUrls);

        foreach (var url in urls)
        {
            var img = await DownloadImage(url);
            if (img != null) return img;
        }

        return null;
    }

    private static async Task<Image?> DownloadImage(string url)
    {
        try
        {
            using var response = await Http.GetAsync(url);
            if (!response.IsSuccessStatusCode) return null;
            await using var stream = await response.Content.ReadAsStreamAsync();
            using var img = Image.FromStream(stream);
            return img.Width >= 16 && img.Height >= 16 ? new Bitmap(img) : null;
        }
        catch
        {
            return null;
        }
    }

    /// <summary>Portrait/square images are center-cropped; wide logos are letterboxed to fit.</summary>
    private static Bitmap PrepareSquareIcon(Image source, int size)
    {
        var bmp = new Bitmap(size, size);
        using var g = Graphics.FromImage(bmp);
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.SmoothingMode = SmoothingMode.HighQuality;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;

        var box = new Rectangle(0, 0, size - 1, size - 1);
        using (var bgPath = WindowChrome.RoundedRect(box, 10))
        using (var bgBrush = new SolidBrush(Theme.Row))
            g.FillPath(bgBrush, bgPath);

        using var clipPath = WindowChrome.RoundedRect(box, 10);
        g.SetClip(clipPath);

        var aspect = source.Width / (double)Math.Max(1, source.Height);
        var pad = 4;
        var inner = size - pad * 2;

        if (aspect > 1.35)
        {
            // Wide wordmark logos (R6, Rocket League, PUBG, etc.) — scale to fit width
            var scale = inner / (double)source.Width;
            var drawW = inner;
            var drawH = Math.Max(1, (int)(source.Height * scale));
            if (drawH > inner)
            {
                scale = inner / (double)source.Height;
                drawH = inner;
                drawW = Math.Max(1, (int)(source.Width * scale));
            }
            var x = pad + (inner - drawW) / 2;
            var y = pad + (inner - drawH) / 2;
            g.DrawImage(source, new Rectangle(x, y, drawW, drawH));
        }
        else
        {
            // Portrait library art or square icons — center crop
            var side = Math.Min(source.Width, source.Height);
            var sx = Math.Max(0, (source.Width - side) / 2);
            var sy = Math.Max(0, (source.Height - side) / 2);
            g.DrawImage(source, new Rectangle(pad, pad, inner, inner),
                new Rectangle(sx, sy, side, side), GraphicsUnit.Pixel);
        }

        return bmp;
    }

    private static Bitmap CreateFallback(GamePreset preset)
    {
        if (preset.Id == "max")
            return CreateMaxPerformanceIcon();

        const int size = 48;
        var bmp = new Bitmap(size, size);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        var rect = new Rectangle(0, 0, size - 1, size - 1);
        using (var path = WindowChrome.RoundedRect(rect, 10))
        using (var brush = new SolidBrush(preset.AccentColor))
            g.FillPath(brush, path);

        var abbrev = preset.Abbrev.Length > 3 ? preset.Abbrev[..3] : preset.Abbrev;
        using var font = new Font("Segoe UI Semibold", abbrev.Length > 2 ? 9F : 11F, FontStyle.Bold);
        TextRenderer.DrawText(g, abbrev.ToUpperInvariant(), font, rect, Color.White,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        return bmp;
    }

    private static Bitmap CreateMaxPerformanceIcon()
    {
        const int size = 48;
        var bmp = new Bitmap(size, size);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;

        var rect = new Rectangle(0, 0, size - 1, size - 1);
        using (var path = WindowChrome.RoundedRect(rect, 10))
        using (var brush = new LinearGradientBrush(rect, Theme.AccentDim, Theme.Accent, 135f))
            g.FillPath(brush, path);

        var cx = size / 2f;
        var cy = size / 2f;
        using var pen = new Pen(Color.FromArgb(220, Theme.BtnTextOnAccent), 2f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        g.DrawLine(pen, cx, cy - 10, cx, cy + 10);
        g.DrawLine(pen, cx - 10, cy, cx + 10, cy);
        g.DrawLine(pen, cx - 7, cy - 7, cx + 7, cy + 7);
        g.DrawLine(pen, cx + 7, cy - 7, cx - 7, cy + 7);
        using var dot = new SolidBrush(Theme.BtnTextOnAccent);
        g.FillEllipse(dot, cx - 3, cy - 3, 6, 6);
        return bmp;
    }
}
