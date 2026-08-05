namespace PreciseOptimizer;

/// <summary>Precise.lol palette — lavender purple accent.</summary>
internal static class Theme
{
    public static readonly Color Bg = Color.FromArgb(15, 15, 22);       // #0f0f16
    public static readonly Color Sidebar = Color.FromArgb(10, 10, 16);  // #0a0a10
    public static readonly Color Panel = Color.FromArgb(12, 12, 18);    // #0c0c12
    public static readonly Color Row = Color.FromArgb(22, 22, 36);      // #161624
    public static readonly Color RowHover = Color.FromArgb(28, 28, 44);
    public static readonly Color Stroke = Color.FromArgb(36, 36, 52);    // #242434
    public static readonly Color Accent = Color.FromArgb(186, 174, 255); // #baaeff
    public static readonly Color AccentDim = Color.FromArgb(138, 127, 212); // #8a7fd4
    public static readonly Color Text = Color.FromArgb(220, 220, 235);   // #dcdceb
    public static readonly Color Muted = Color.FromArgb(140, 140, 165);  // #8c8ca5
    public static readonly Color Dim = Color.FromArgb(90, 90, 115);      // #5a5a73
    public static readonly Color Off = Color.FromArgb(36, 36, 52);
    public static readonly Color LogBg = Color.FromArgb(10, 10, 16);    // #0a0a10
    public static readonly Color BtnTextOnAccent = Color.FromArgb(15, 15, 22);

    public static readonly Font TitleFont = new("Segoe UI Semibold", 18F, FontStyle.Bold);
    public static readonly Font SubFont = new("Segoe UI", 10F);
    public static readonly Font BoldFont = new("Segoe UI Semibold", 10F, FontStyle.Bold);
    public static readonly Font SmallFont = new("Segoe UI", 9F);
    public static readonly Font SectionFont = new("Segoe UI Semibold", 8.5F, FontStyle.Bold);
    public static readonly Font MonoFont = new("Consolas", 10F);

    public static readonly Padding CardPadding = new(14, 12, 14, 12);
}
