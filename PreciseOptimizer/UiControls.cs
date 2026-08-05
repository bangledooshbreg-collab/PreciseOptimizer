using System.Drawing.Drawing2D;

namespace PreciseOptimizer;

internal sealed class MetricRingControl : Control
{
    public string Title { get; set; } = "CPU";
    public double Value { get; set; }
    public string Subtitle { get; set; } = "";

    public MetricRingControl()
    {
        MinimumSize = new Size(160, 150);
        Size = new Size(180, 150);
        Dock = DockStyle.Fill;
        Margin = new Padding(6);
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
        BackColor = Theme.Bg;
    }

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

        var rect = new Rectangle(0, 0, Width - 1, Height - 1);
        using (var path = WindowChrome.RoundedRect(rect, 12))
        using (var brush = new SolidBrush(Theme.Panel))
            g.FillPath(brush, path);
        using (var path = WindowChrome.RoundedRect(rect, 12))
        using (var pen = new Pen(Theme.Stroke, 1f))
            g.DrawPath(pen, path);

        TextRenderer.DrawText(g, Title, Theme.BoldFont, new Rectangle(14, 12, Width - 28, 20), Theme.Text,
            TextFormatFlags.Left);

        var ring = new Rectangle(Width / 2 - 42, 38, 84, 84);
        using (var track = new Pen(Theme.Off, 8f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            g.DrawArc(track, ring, 0, 360);

        var sweep = (float)(Value / 100.0 * 360.0);
        using (var arc = new Pen(Theme.Accent, 8f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            g.DrawArc(arc, ring, -90, sweep);

        var pct = $"{Value:0}%";
        TextRenderer.DrawText(g, pct, new Font("Segoe UI Semibold", 16F, FontStyle.Bold),
            ring, Theme.Accent, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

        if (!string.IsNullOrEmpty(Subtitle))
        {
            TextRenderer.DrawText(g, Subtitle, Theme.SmallFont, new Rectangle(14, Height - 28, Width - 28, 20),
                Theme.Muted, TextFormatFlags.Left);
        }
    }
}

internal sealed class LineChartControl : Control
{
    private readonly List<double> _points = new();
    public string Title { get; set; } = "Chart";
    public string CurrentLabel { get; set; } = "";
    public int MaxPoints { get; set; } = 60;

    public LineChartControl()
    {
        MinimumSize = new Size(140, 90);
        Dock = DockStyle.Fill;
        Margin = new Padding(6, 8, 6, 8);
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
        BackColor = Theme.Bg;
    }

    public void PushValue(double value)
    {
        _points.Add(Math.Clamp(value, 0, 100));
        while (_points.Count > MaxPoints) _points.RemoveAt(0);
        Invalidate();
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        using var brush = new SolidBrush(Theme.Bg);
        e.Graphics.FillRectangle(brush, ClientRectangle);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        var rect = new Rectangle(1, 1, Width - 3, Height - 3);
        using (var path = WindowChrome.RoundedRect(rect, 12))
        using (var brush = new SolidBrush(Theme.Panel))
            g.FillPath(brush, path);
        using (var path = WindowChrome.RoundedRect(rect, 12))
        using (var pen = new Pen(Theme.Stroke, 1f))
            g.DrawPath(pen, path);

        TextRenderer.DrawText(g, Title, Theme.BoldFont, new Rectangle(14, 10, Width - 120, 22), Theme.Text, TextFormatFlags.Left);
        if (!string.IsNullOrEmpty(CurrentLabel))
        {
            var badge = new Rectangle(Width - 111, 10, 96, 24);
            using var bp = WindowChrome.RoundedRect(badge, 6);
            using var bb = new SolidBrush(Theme.Row);
            g.FillPath(bb, bp);
            TextRenderer.DrawText(g, CurrentLabel, Theme.SmallFont, badge, Theme.Accent,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }

        var chart = new Rectangle(14, 40, Width - 28, Height - 52);
        using (var grid = new Pen(Color.FromArgb(30, Theme.Stroke)))
        {
            for (var i = 1; i < 4; i++)
            {
                var y = chart.Top + chart.Height * i / 4;
                g.DrawLine(grid, chart.Left, y, chart.Right, y);
            }
        }

        if (_points.Count >= 2)
        {
            var pts = new PointF[_points.Count];
            for (var i = 0; i < _points.Count; i++)
            {
                var x = chart.Left + (float)i / Math.Max(1, MaxPoints - 1) * chart.Width;
                var y = chart.Bottom - (float)(_points[i] / 100.0) * chart.Height;
                pts[i] = new PointF(x, y);
            }
            using var line = new Pen(Theme.Accent, 2f);
            g.DrawLines(line, pts);
            using var fillPath = new GraphicsPath();
            fillPath.AddLines(pts);
            fillPath.AddLine(pts[^1].X, chart.Bottom, pts[0].X, chart.Bottom);
            fillPath.CloseFigure();
            using var fill = new LinearGradientBrush(chart, Color.FromArgb(60, Theme.Accent), Color.FromArgb(0, Theme.Accent), 90f);
            g.FillPath(fill, fillPath);
        }
    }
}

internal sealed class DiskUsageControl : Control
{
    public double UsedGb { get; set; }
    public double TotalGb { get; set; }
    public double Percent { get; set; }

    public DiskUsageControl()
    {
        MinimumSize = new Size(180, 150);
        Size = new Size(220, 150);
        Dock = DockStyle.Fill;
        Margin = new Padding(6);
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
        BackColor = Theme.Bg;
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        using var brush = new SolidBrush(Theme.Bg);
        e.Graphics.FillRectangle(brush, ClientRectangle);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        var rect = new Rectangle(0, 0, Width - 1, Height - 1);
        using (var path = WindowChrome.RoundedRect(rect, 12))
        using (var brush = new SolidBrush(Theme.Panel))
            g.FillPath(brush, path);
        using (var path = WindowChrome.RoundedRect(rect, 12))
        using (var pen = new Pen(Theme.Stroke, 1f))
            g.DrawPath(pen, path);

        TextRenderer.DrawText(g, "Disk Usage", Theme.BoldFont, new Rectangle(14, 12, Width - 28, 20), Theme.Text, TextFormatFlags.Left);

        var bar = new Rectangle(14, 50, Width - 28, 10);
        using (var track = new SolidBrush(Theme.Off))
            g.FillRectangle(track, bar);
        var fillW = (int)(bar.Width * (Percent / 100.0));
        if (fillW > 0)
        {
            var fillRect = new Rectangle(bar.X, bar.Y, fillW, bar.Height);
            using var grad = new LinearGradientBrush(fillRect, Theme.AccentDim, Theme.Accent, 0f);
            g.FillRectangle(grad, fillRect);
        }

        var text = $"{UsedGb:0.#} GB of {TotalGb:0.#} GB used";
        TextRenderer.DrawText(g, text, Theme.SmallFont, new Rectangle(14, 72, Width - 28, 40), Theme.Muted,
            TextFormatFlags.Top | TextFormatFlags.WordBreak);
        TextRenderer.DrawText(g, $"{Percent:0}%", Theme.BoldFont, new Rectangle(14, 110, Width - 28, 24), Theme.Accent, TextFormatFlags.Left);
    }
}

internal sealed class StatCard : Control
{
    public string Label { get; set; } = "";
    public string Value { get; set; } = "";

    public StatCard()
    {
        Height = 36;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
        BackColor = Theme.Panel;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        TextRenderer.DrawText(e.Graphics, Label, Theme.SmallFont, new Rectangle(0, 0, 100, Height), Theme.Muted, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
        TextRenderer.DrawText(e.Graphics, Value, Theme.BoldFont, new Rectangle(100, 0, Width - 100, Height), Theme.Text, TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
    }
}
