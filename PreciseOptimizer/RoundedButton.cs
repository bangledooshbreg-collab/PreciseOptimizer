using System.Drawing.Drawing2D;

namespace PreciseOptimizer;

internal sealed class RoundedButton : Control
{
    private bool _hover;
    private bool _pressed;

    public Color FillColor { get; set; } = Theme.Row;
    public Color HoverColor { get; set; } = Theme.RowHover;
    public Color TextColor { get; set; } = Theme.Text;
    public Color BorderColor { get; set; } = Theme.Stroke;
    public bool ShowBorder { get; set; } = true;
    public int CornerRadius { get; set; } = 10;

    public RoundedButton()
    {
        Height = 36;
        MinimumSize = new Size(80, 36);
        Cursor = Cursors.Hand;
        Font = Theme.SubFont;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Theme.Bg;
    }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; _pressed = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { _pressed = true; Invalidate(); base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { _pressed = false; Invalidate(); base.OnMouseUp(e); }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        using var brush = new SolidBrush(Theme.Bg);
        e.Graphics.FillRectangle(brush, ClientRectangle);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        var rect = new Rectangle(1, 1, Math.Max(1, Width - 3), Math.Max(1, Height - 3));
        var fill = _pressed ? ControlPaint.Dark(FillColor) : _hover ? HoverColor : FillColor;

        using (var path = WindowChrome.RoundedRect(rect, CornerRadius))
        using (var brush = new SolidBrush(fill))
            g.FillPath(brush, path);

        if (ShowBorder)
        {
            using var path = WindowChrome.RoundedRect(rect, CornerRadius);
            using var pen = new Pen(BorderColor, 1f);
            g.DrawPath(pen, path);
        }

        var flags = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis;
        var textColor = _hover && ShowBorder ? Theme.Text : TextColor;
        TextRenderer.DrawText(g, Text, Font, rect, textColor, flags);
    }
}
