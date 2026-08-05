namespace PreciseOptimizer;

internal sealed class ToggleSwitch : Control
{
    public event EventHandler? CheckedChanged;

    private bool _checked;

    public bool Checked
    {
        get => _checked;
        set
        {
            if (_checked == value) return;
            _checked = value;
            CheckedChanged?.Invoke(this, EventArgs.Empty);
            Invalidate();
        }
    }

    public ToggleSwitch()
    {
        SetStyle(
            ControlStyles.AllPaintingInWmPaint
            | ControlStyles.OptimizedDoubleBuffer
            | ControlStyles.UserPaint
            | ControlStyles.ResizeRedraw,
            true);
        BackColor = Theme.Panel;
        Size = new Size(44, 22);
        Cursor = Cursors.Hand;
    }

    protected override void OnClick(EventArgs e)
    {
        base.OnClick(e);
        Checked = !Checked;
    }

    protected override void OnPaintBackground(PaintEventArgs pevent)
    {
        using var brush = new SolidBrush(Theme.Panel);
        pevent.Graphics.FillRectangle(brush, ClientRectangle);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.HighQuality;

        using (var bg = new SolidBrush(Theme.Panel))
            g.FillRectangle(bg, ClientRectangle);

        var track = Checked ? Theme.AccentDim : Theme.Off;
        var knob = Checked ? Theme.Accent : Theme.Muted;

        var trackRect = new Rectangle(0, 3, Width - 1, Height - 7);
        var trackRadius = Math.Max(1, trackRect.Height / 2);

        using var trackBrush = new SolidBrush(track);
        using (var path = WindowChrome.RoundedRect(trackRect, trackRadius))
            g.FillPath(trackBrush, path);

        var knobSize = trackRect.Height;
        var knobX = Checked ? trackRect.Right - knobSize + 1 : trackRect.X + 1;
        using var knobBrush = new SolidBrush(knob);
        g.FillEllipse(knobBrush, knobX, trackRect.Y, knobSize, knobSize);
    }
}
