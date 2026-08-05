using System.Drawing.Drawing2D;

namespace PreciseOptimizer;

/// <summary>Thin themed vertical scrollbar.</summary>
internal sealed class DarkVScrollBar : Control
{
    private int _max;
    private int _value;
    private int _pageSize;
    private bool _thumbDrag;
    private int _dragStartY;
    private int _dragStartValue;

    public event EventHandler? ValueChanged;

    public int Value
    {
        get => _value;
        set
        {
            var v = Math.Clamp(value, 0, _max);
            if (v == _value) return;
            _value = v;
            Invalidate();
            ValueChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public DarkVScrollBar()
    {
        Width = 10;
        Cursor = Cursors.Hand;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Theme.Bg;
    }

    public void SetScroll(int value, int max, int pageSize)
    {
        _max = Math.Max(0, max);
        _pageSize = Math.Max(1, pageSize);
        _value = Math.Clamp(value, 0, _max);
        Visible = _max > 0;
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

        var track = new Rectangle(2, 2, Width - 4, Height - 4);
        using (var brush = new SolidBrush(Theme.Off))
        using (var path = WindowChrome.RoundedRect(track, 4))
            g.FillPath(brush, path);

        if (_max <= 0) return;

        var thumbH = Math.Max(28, (int)(track.Height * (_pageSize / (double)(_pageSize + _max))));
        var travel = Math.Max(1, track.Height - thumbH);
        var thumbY = track.Y + (int)(travel * (_value / (double)_max));
        var thumb = new Rectangle(track.X + 1, thumbY, track.Width - 2, thumbH);

        using var thumbBrush = new LinearGradientBrush(thumb, Theme.AccentDim, Theme.Accent, 90f);
        using var thumbPath = WindowChrome.RoundedRect(thumb, 4);
        g.FillPath(thumbBrush, thumbPath);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (!ThumbRect().Contains(e.Location))
        {
            var thumb = ThumbRect();
            Value = e.Y < thumb.Y ? Math.Max(0, _value - _pageSize) : Math.Min(_max, _value + _pageSize);
            return;
        }
        _thumbDrag = true;
        _dragStartY = e.Y;
        _dragStartValue = _value;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (!_thumbDrag) return;
        var track = new Rectangle(2, 2, Width - 4, Height - 4);
        var thumbH = Math.Max(28, (int)(track.Height * (_pageSize / (double)(_pageSize + _max))));
        var travel = Math.Max(1, track.Height - thumbH);
        var delta = e.Y - _dragStartY;
        Value = _dragStartValue + (int)(delta * (_max / (double)travel));
    }

    protected override void OnMouseUp(MouseEventArgs e) => _thumbDrag = false;

    private Rectangle ThumbRect()
    {
        var track = new Rectangle(2, 2, Width - 4, Height - 4);
        if (_max <= 0) return Rectangle.Empty;
        var thumbH = Math.Max(28, (int)(track.Height * (_pageSize / (double)(_pageSize + _max))));
        var travel = Math.Max(1, track.Height - thumbH);
        var thumbY = track.Y + (int)(travel * (_value / (double)_max));
        return new Rectangle(track.X + 1, thumbY, track.Width - 2, thumbH);
    }
}

/// <summary>Scroll area with dark thin scrollbar — no native white bar, no top clip.</summary>
internal sealed class ScrollContainer : Panel
{
    private readonly DarkVScrollBar _bar;
    private int _scrollY;
    private int _contentHeight;
    private readonly int _padLeft;
    private readonly int _padRight;

    public Panel Content { get; }

    public ScrollContainer(int padding = 16, int? rightPadding = null)
    {
        _padLeft = padding;
        _padRight = rightPadding ?? Math.Max(4, padding / 2);
        DoubleBuffered = true;
        BackColor = Theme.Bg;

        Content = new Panel
        {
            BackColor = Theme.Bg,
            Location = new Point(_padLeft, 0),
        };
        Controls.Add(Content);

        _bar = new DarkVScrollBar { Dock = DockStyle.Right, Width = 10 };
        Controls.Add(_bar);
        _bar.BringToFront();

        _bar.ValueChanged += (_, _) =>
        {
            _scrollY = _bar.Value;
            ApplyScroll();
        };

        Resize += (_, _) => Sync();
        MouseWheel += OnWheel;
        Content.MouseWheel += OnWheel;
    }

    public void SetContentHeight(int height) => _contentHeight = height;

    public void Sync()
    {
        var barW = _bar.Visible ? _bar.Width : 0;
        Content.Width = Math.Max(80, ClientSize.Width - _padLeft - _padRight - barW);
        Content.Height = Math.Max(0, _contentHeight);

        var viewH = Math.Max(1, ClientSize.Height);
        var maxScroll = Math.Max(0, Content.Height - viewH);
        _scrollY = Math.Clamp(_scrollY, 0, maxScroll);
        _bar.SetScroll(_scrollY, maxScroll, viewH);
        ApplyScroll();
    }

    public void ScrollBy(int delta)
    {
        var viewH = Math.Max(1, ClientSize.Height);
        var maxScroll = Math.Max(0, Content.Height - viewH);
        _scrollY = Math.Clamp(_scrollY - delta / 3, 0, maxScroll);
        _bar.SetScroll(_scrollY, maxScroll, viewH);
        ApplyScroll();
    }

    public void ResetScroll()
    {
        _scrollY = 0;
        Sync();
    }

    private void ApplyScroll()
    {
        Content.Left = _padLeft;
        Content.Top = -_scrollY;
    }

    private void OnWheel(object? sender, MouseEventArgs e) => ScrollBy(e.Delta);

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        ScrollBy(e.Delta);
        base.OnMouseWheel(e);
    }
}

/// <summary>Read-only log view with themed scrollbar instead of native white bar.</summary>
internal sealed class ThemedLogBox : Panel
{
    private const int EmGetLineCount = 0xBA;
    private const int EmGetFirstVisibleLine = 0xCE;
    private const int EmLineScroll = 0xB6;

    private readonly TextBox _box;
    private readonly DarkVScrollBar _bar;
    private bool _syncingScroll;

    public ThemedLogBox()
    {
        Dock = DockStyle.Fill;
        BackColor = Theme.LogBg;
        Margin = new Padding(0, 8, 0, 0);

        _box = new TextBox
        {
            Multiline = true,
            ReadOnly = true,
            BorderStyle = BorderStyle.None,
            BackColor = Theme.LogBg,
            ForeColor = Theme.Muted,
            Font = Theme.MonoFont,
            Dock = DockStyle.Fill,
            ScrollBars = ScrollBars.None,
            WordWrap = true,
        };

        _bar = new DarkVScrollBar { Dock = DockStyle.Right, Width = 10 };

        Controls.Add(_box);
        Controls.Add(_bar);
        _bar.BringToFront();

        _bar.ValueChanged += (_, _) => ApplyBarScroll();
        _box.TextChanged += (_, _) => SyncBar();
        _box.HandleCreated += (_, _) => SyncBar();
        _box.MouseWheel += OnWheel;
        Resize += (_, _) => SyncBar();
        MouseWheel += OnWheel;
    }

    public void AppendText(string text)
    {
        _box.AppendText(text);
        _box.SelectionStart = _box.TextLength;
        _box.ScrollToCaret();
        SyncBar();
    }

    private void OnWheel(object? sender, MouseEventArgs e)
    {
        if (!_box.IsHandleCreated) return;
        ScrollLines(e.Delta > 0 ? -3 : 3);
    }

    private void ScrollLines(int lines)
    {
        if (!_box.IsHandleCreated) return;
        SendMessage(_box.Handle, EmLineScroll, 0, lines);
        SyncBar();
    }

    private void SyncBar()
    {
        if (!_box.IsHandleCreated || _syncingScroll) return;

        var totalLines = SendMessage(_box.Handle, EmGetLineCount, 0, 0).ToInt32();
        var visibleLines = VisibleLineCount();
        var firstLine = SendMessage(_box.Handle, EmGetFirstVisibleLine, 0, 0).ToInt32();
        var maxScroll = Math.Max(0, totalLines - visibleLines);
        _bar.SetScroll(Math.Clamp(firstLine, 0, maxScroll), maxScroll, visibleLines);
    }

    private int VisibleLineCount()
    {
        var lineHeight = TextRenderer.MeasureText("Ag", _box.Font, Size.Empty, TextFormatFlags.NoPadding).Height;
        return Math.Max(1, _box.ClientSize.Height / Math.Max(1, lineHeight));
    }

    private void ApplyBarScroll()
    {
        if (!_box.IsHandleCreated || _syncingScroll) return;

        _syncingScroll = true;
        try
        {
            var firstLine = SendMessage(_box.Handle, EmGetFirstVisibleLine, 0, 0).ToInt32();
            var delta = _bar.Value - firstLine;
            if (delta != 0)
                SendMessage(_box.Handle, EmLineScroll, 0, delta);
        }
        finally
        {
            _syncingScroll = false;
        }
    }

    [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Auto)]
    private static extern IntPtr SendMessage(IntPtr hWnd, int msg, int wParam, int lParam);
}
