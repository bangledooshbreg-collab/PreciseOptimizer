using System.Drawing;
using System.Drawing.Imaging;

if (args.Length < 2)
{
    Console.Error.WriteLine("Usage: GenerateAppIcon <input.png> <output.ico>");
    return 1;
}

var input = args[0];
var output = args[1];
if (!File.Exists(input))
{
    Console.Error.WriteLine($"Input not found: {input}");
    return 1;
}

using var source = new Bitmap(input);
MakeNearBlackTransparent(source);

var sizes = new[] { 16, 32, 48, 256 };
using var stream = File.Open(output, FileMode.Create);
using var writer = new BinaryWriter(stream);

writer.Write((ushort)0);
writer.Write((ushort)1);
writer.Write((ushort)sizes.Length);

var images = new List<(int size, byte[] png)>();
foreach (var size in sizes)
{
    using var bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb);
    using (var g = Graphics.FromImage(bmp))
    {
        g.Clear(Color.Transparent);
        g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.HighQuality;
        var pad = Math.Max(1, size / 16);
        g.DrawImage(source, pad, pad, size - pad * 2, size - pad * 2);
    }

    using var ms = new MemoryStream();
    bmp.Save(ms, ImageFormat.Png);
    images.Add((size, ms.ToArray()));
}

var offset = 6 + 16 * sizes.Length;
foreach (var (size, png) in images)
{
    writer.Write((byte)(size == 256 ? 0 : size));
    writer.Write((byte)(size == 256 ? 0 : size));
    writer.Write((byte)0);
    writer.Write((byte)0);
    writer.Write((ushort)1);
    writer.Write((ushort)32);
    writer.Write((uint)png.Length);
    writer.Write((uint)offset);
    offset += png.Length;
}

foreach (var (_, png) in images)
    writer.Write(png);

Console.WriteLine($"Wrote {output} ({sizes.Length} sizes)");
return 0;

static void MakeNearBlackTransparent(Bitmap bmp)
{
    for (var y = 0; y < bmp.Height; y++)
    {
        for (var x = 0; x < bmp.Width; x++)
        {
            var c = bmp.GetPixel(x, y);
            if (c.R < 24 && c.G < 24 && c.B < 24)
                bmp.SetPixel(x, y, Color.Transparent);
        }
    }
}
