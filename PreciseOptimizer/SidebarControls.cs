using System.Drawing.Drawing2D;

namespace PreciseOptimizer;

internal enum NavIcon
{
    Home, Activity, Bolt, Gamepad, Cpu, Gpu, Wifi, Trash, Sliders, Monitor, Info, Sparkles,
}

internal static class NavIconRenderer
{
    public static void Draw(Graphics g, NavIcon icon, Rectangle bounds, Color color)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var pen = new Pen(color, 1.6f) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round };
        using var brush = new SolidBrush(color);
        var cx = bounds.X + bounds.Width / 2f;
        var cy = bounds.Y + bounds.Height / 2f;

        switch (icon)
        {
            case NavIcon.Home:
                g.DrawPolygon(pen, new[]
                {
                    new PointF(cx, cy - 6),
                    new PointF(cx + 7, cy),
                    new PointF(cx + 7, cy + 7),
                    new PointF(cx - 7, cy + 7),
                    new PointF(cx - 7, cy),
                });
                g.DrawRectangle(pen, cx - 3, cy + 1, 6, 6);
                break;
            case NavIcon.Activity:
                g.DrawLines(pen, new[] { new PointF(cx - 7, cy + 2), new PointF(cx - 2, cy - 5), new PointF(cx + 2, cy + 5), new PointF(cx + 7, cy - 3) });
                break;
            case NavIcon.Bolt:
                g.FillPolygon(brush, new[] { new PointF(cx + 1, cy - 7), new PointF(cx - 4, cy + 1), new PointF(cx, cy + 1), new PointF(cx - 1, cy + 7), new PointF(cx + 4, cy - 1), new PointF(cx, cy - 1) });
                break;
            case NavIcon.Gamepad:
                g.DrawRoundedRectangle(pen, cx - 7, cy - 4, 14, 9, 4);
                g.FillEllipse(brush, cx - 5, cy - 1, 3, 3);
                g.FillEllipse(brush, cx + 2, cy - 1, 3, 3);
                break;
            case NavIcon.Cpu:
                g.DrawRectangle(pen, cx - 5, cy - 5, 10, 10);
                for (var i = -1; i <= 1; i++)
                {
                    g.DrawLine(pen, cx + i * 3, cy - 8, cx + i * 3, cy - 5);
                    g.DrawLine(pen, cx + i * 3, cy + 5, cx + i * 3, cy + 8);
                    g.DrawLine(pen, cx - 8, cy + i * 3, cx - 5, cy + i * 3);
                    g.DrawLine(pen, cx + 5, cy + i * 3, cx + 8, cy + i * 3);
                }
                break;
            case NavIcon.Gpu:
                g.DrawRectangle(pen, cx - 7, cy - 3, 14, 8);
                g.DrawLine(pen, cx - 4, cy + 5, cx - 4, cy + 7);
                g.DrawLine(pen, cx + 4, cy + 5, cx + 4, cy + 7);
                break;
            case NavIcon.Wifi:
                for (var r = 2; r <= 6; r += 2)
                    g.DrawArc(pen, cx - r, cy - r + 2, r * 2, r * 2, 205, 130);
                g.FillEllipse(brush, cx - 1.5f, cy + 4, 3, 3);
                break;
            case NavIcon.Trash:
                g.DrawLine(pen, cx - 5, cy - 5, cx + 5, cy - 5);
                g.DrawLine(pen, cx - 2, cy - 5, cx - 2, cy - 7);
                g.DrawLine(pen, cx + 2, cy - 5, cx + 2, cy - 7);
                g.DrawRectangle(pen, cx - 4, cy - 3, 8, 9);
                break;
            case NavIcon.Sliders:
                g.DrawLine(pen, cx - 6, cy - 4, cx + 6, cy - 4);
                g.DrawLine(pen, cx - 6, cy + 4, cx + 6, cy + 4);
                g.FillEllipse(brush, cx - 1, cy - 6, 4, 4);
                g.FillEllipse(brush, cx + 1, cy + 2, 4, 4);
                break;
            case NavIcon.Monitor:
                g.DrawRectangle(pen, cx - 7, cy - 6, 14, 9);
                g.DrawLine(pen, cx - 3, cy + 3, cx + 3, cy + 3);
                g.DrawLine(pen, cx, cy + 3, cx, cy + 6);
                break;
            case NavIcon.Info:
                g.DrawEllipse(pen, cx - 6, cy - 6, 12, 12);
                g.DrawLine(pen, cx, cy - 2, cx, cy + 4);
                g.FillEllipse(brush, cx - 1, cy - 5, 2, 2);
                break;
            case NavIcon.Sparkles:
                g.DrawLine(pen, cx, cy - 7, cx, cy + 7);
                g.DrawLine(pen, cx - 7, cy, cx + 7, cy);
                g.DrawLine(pen, cx - 5, cy - 5, cx + 5, cy + 5);
                g.DrawLine(pen, cx + 5, cy - 5, cx - 5, cy + 5);
                g.FillEllipse(brush, cx - 2, cy - 2, 4, 4);
                break;
        }
    }

    private static void DrawRoundedRectangle(this Graphics g, Pen pen, float x, float y, float w, float h, float r)
    {
        using var path = WindowChrome.RoundedRect(Rectangle.Round(new RectangleF(x, y, w, h)), (int)r);
        g.DrawPath(pen, path);
    }
}

internal sealed class SidebarButton : Control
{
    private bool _selected;
    private readonly NavIcon _icon;

    public bool Selected
    {
        get => _selected;
        set { _selected = value; Invalidate(); }
    }

    public SidebarButton(string text, NavIcon icon)
    {
        _icon = icon;
        Text = text;
        Height = 44;
        Dock = DockStyle.Top;
        Cursor = Cursors.Hand;
        Font = Theme.SubFont;
        Margin = new Padding(0, 2, 0, 2);
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
        BackColor = Theme.Sidebar;
    }

    protected override void OnMouseEnter(EventArgs e) { Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { Invalidate(); base.OnMouseLeave(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        var pill = new Rectangle(8, 3, Width - 16, Height - 6);
        var hover = ClientRectangle.Contains(PointToClient(Cursor.Position));

        if (_selected)
        {
            using (var glow = new GraphicsPath())
            {
                glow.AddEllipse(pill.X - 4, pill.Y + 2, pill.Width + 8, pill.Height - 4);
                using var glowBrush = new PathGradientBrush(glow)
                {
                    CenterColor = Color.FromArgb(35, Theme.Accent),
                    SurroundColors = new[] { Color.FromArgb(0, Theme.Accent) },
                };
                g.FillPath(glowBrush, glow);
            }

            using var path = WindowChrome.RoundedRect(pill, 12);
            using var fill = new LinearGradientBrush(pill, Color.FromArgb(220, 32, 32, 48), Color.FromArgb(200, 24, 24, 38), 90f);
            g.FillPath(fill, path);
            using var border = new Pen(Color.FromArgb(80, Theme.Stroke), 1f);
            g.DrawPath(border, path);
        }
        else if (hover)
        {
            using var path = WindowChrome.RoundedRect(pill, 10);
            using var brush = new SolidBrush(Color.FromArgb(35, Theme.Row));
            g.FillPath(brush, path);
        }

        var iconColor = _selected ? Theme.Text : hover ? Theme.Text : Theme.Muted;
        NavIconRenderer.Draw(g, _icon, new Rectangle(pill.X + 12, pill.Y + (pill.Height - 18) / 2, 18, 18), iconColor);

        var textRect = new Rectangle(pill.X + 38, pill.Y, pill.Width - 58, pill.Height);
        var textColor = _selected ? Theme.Text : hover ? Theme.Text : Theme.Muted;
        TextRenderer.DrawText(g, Text, _selected ? Theme.BoldFont : Font, textRect, textColor,
            TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);

        if (_selected)
        {
            using var chevron = new Pen(Theme.Muted, 1.8f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            var chevX = pill.Right - 18;
            var chevY = pill.Y + pill.Height / 2;
            g.DrawLine(chevron, chevX, chevY - 4, chevX + 4, chevY);
            g.DrawLine(chevron, chevX, chevY + 4, chevX + 4, chevY);
        }
    }
}

internal sealed class BrandHeader : Control
{
    public BrandHeader()
    {
        Height = 56;
        Dock = DockStyle.Top;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
        BackColor = Theme.Sidebar;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        var logo = new Rectangle(0, 8, 36, 36);
        using (var path = WindowChrome.RoundedRect(logo, 10))
        {
            using var fill = new SolidBrush(Color.FromArgb(255, 20, 20, 30));
            g.FillPath(fill, path);
            using var border = new Pen(Color.FromArgb(100, Theme.Stroke), 1f);
            g.DrawPath(border, path);
        }
        PreciseLogo.Draw(g, new Rectangle(4, 12, 28, 28));

        TextRenderer.DrawText(g, "Precise Optimizer", new Font("Segoe UI Semibold", 13F, FontStyle.Bold),
            new Rectangle(44, 10, Width - 44, 22), Theme.Text,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

        TextRenderer.DrawText(g, "Ultimate PC Optimizer", Theme.SmallFont,
            new Rectangle(46, 32, Width - 46, 18), Theme.Muted,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
    }
}

internal sealed class PageHeaderControl : Control
{
    public string Breadcrumb { get; set; } = "Dashboard";
    public string Title { get; set; } = "Dashboard";
    public string Subtitle { get; set; } = "System Overview";
    public NavIcon BreadcrumbIcon { get; set; } = NavIcon.Home;

    private readonly Font _titleFont = new("Segoe UI Semibold", 22F, FontStyle.Bold);

    public PageHeaderControl()
    {
        Height = 100;
        Dock = DockStyle.Fill;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
        BackColor = Theme.Bg;
    }

    public void SetPage(string breadcrumb, string title, string subtitle, NavIcon icon)
    {
        Breadcrumb = breadcrumb;
        Title = title;
        Subtitle = subtitle;
        BreadcrumbIcon = icon;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        const int crumbY = 4;
        const int crumbH = 20;
        const int iconSize = 14;
        var iconY = crumbY + (crumbH - iconSize) / 2;
        var iconRect = new Rectangle(0, iconY, iconSize, iconSize);
        NavIconRenderer.Draw(g, BreadcrumbIcon, iconRect, Theme.Muted);

        var crumb = $" / {Breadcrumb}";
        var textX = iconSize + 6;
        TextRenderer.DrawText(g, crumb, Theme.SmallFont, new Rectangle(textX, crumbY, Width - textX, crumbH), Theme.Muted,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

        var titleRect = new Rectangle(0, 28, Width, 40);
        TextRenderer.DrawText(g, Title, _titleFont, titleRect, Theme.Text,
            TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.EndEllipsis);

        TextRenderer.DrawText(g, Subtitle, Theme.SubFont, new Rectangle(0, 72, Width, 28), Theme.Muted,
            TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
    }
}
