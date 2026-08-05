using System.Drawing.Drawing2D;

namespace PreciseOptimizer;

internal sealed class GamePresetCard : Control
{
    public event EventHandler? PresetClicked;

    public string PresetId { get; }
    public GamePreset Preset { get; }

    private bool _hover;
    private bool _selected;
    private Image? _icon;

    public bool Selected
    {
        get => _selected;
        set { _selected = value; Invalidate(); }
    }

    public Image? Icon
    {
        get => _icon;
        set { _icon = value; Invalidate(); }
    }

    public GamePresetCard(GamePreset preset)
    {
        Preset = preset;
        PresetId = preset.Id;
        Height = 84;
        MinimumSize = new Size(180, 84);
        Cursor = Cursors.Hand;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
        BackColor = Theme.Bg;
    }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnClick(EventArgs e) { PresetClicked?.Invoke(this, EventArgs.Empty); base.OnClick(e); }

    protected override void OnPaintBackground(PaintEventArgs pevent)
    {
        using var brush = new SolidBrush(Theme.Bg);
        pevent.Graphics.FillRectangle(brush, ClientRectangle);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        var rect = new Rectangle(0, 0, Width - 1, Height - 1);
        var fill = _selected ? Theme.Row : _hover ? Theme.RowHover : Theme.Panel;

        using (var path = WindowChrome.RoundedRect(rect, 10))
        using (var brush = new SolidBrush(fill))
            g.FillPath(brush, path);

        var borderColor = _selected ? Theme.Accent : Theme.Stroke;
        using (var path = WindowChrome.RoundedRect(rect, 10))
        using (var pen = new Pen(borderColor, _selected ? 1.5f : 1f))
            g.DrawPath(pen, path);

        var iconRect = new Rectangle(14, 18, 48, 48);
        if (_icon != null)
        {
            g.DrawImage(_icon, iconRect);
        }
        else
        {
            using var path = WindowChrome.RoundedRect(iconRect, 10);
            using var brush = new SolidBrush(Preset.AccentColor);
            g.FillPath(brush, path);
            var abbrev = Preset.Abbrev.Length > 3 ? Preset.Abbrev[..3] : Preset.Abbrev;
            using var font = new Font("Segoe UI Semibold", abbrev.Length > 2 ? 9F : 11F, FontStyle.Bold);
            TextRenderer.DrawText(g, abbrev.ToUpperInvariant(), font, iconRect, Color.White,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }

        var textX = 72;
        TextRenderer.DrawText(g, Preset.Name, Theme.BoldFont, new Rectangle(textX, 16, Width - textX - 12, 20),
            Theme.Text, TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
        TextRenderer.DrawText(g, Preset.Tagline, Theme.SmallFont, new Rectangle(textX, 36, Width - textX - 12, 18),
            Theme.Muted, TextFormatFlags.Left | TextFormatFlags.EndEllipsis);

        var badge = $"{Preset.TweakIds.Count} tweaks";
        var badgeSize = TextRenderer.MeasureText(badge, Theme.SectionFont);
        var badgeRect = new Rectangle(textX, 58, badgeSize.Width + 10, 18);
        using (var path = WindowChrome.RoundedRect(badgeRect, 6))
        using (var brush = new SolidBrush(Color.FromArgb(40, Theme.Accent.R, Theme.Accent.G, Theme.Accent.B)))
            g.FillPath(brush, path);
        TextRenderer.DrawText(g, badge, Theme.SectionFont, badgeRect, Theme.Accent,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }
}
