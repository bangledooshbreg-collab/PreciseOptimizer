using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace PreciseOptimizer;

/// <summary>Borderless window: rounded corners, shadow, drag, edge resize, custom caption buttons.</summary>
internal static class WindowChrome
{
    private const int ResizeBorder = 7;
    private const int CornerRadius = 14;

    private const int WM_NCHITTEST = 0x0084;
    private const int HTCLIENT = 1;
    private const int HTLEFT = 10;
    private const int HTRIGHT = 11;
    private const int HTTOP = 12;
    private const int HTTOPLEFT = 13;
    private const int HTTOPRIGHT = 14;
    private const int HTBOTTOM = 15;
    private const int HTBOTTOMLEFT = 16;
    private const int HTBOTTOMRIGHT = 17;
    private const int HTCAPTION = 2;

    private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
    private const int DWMWCP_ROUND = 2;

    public static void Apply(Form form, params Control[] dragRegions)
    {
        form.FormBorderStyle = FormBorderStyle.None;
        form.BackColor = Theme.Bg;

        form.HandleCreated += (_, _) => EnableRoundCorners(form);
        EnableDrag(form, dragRegions);

        form.Load += (_, _) => { /* no region clip */ };
        form.ResizeEnd += (_, _) => { /* border painted only */ };

        form.Paint += (_, e) => DrawOuterBorder(form, e.Graphics);
    }

    public static bool ProcessHitTest(Form form, ref Message m)
    {
        if (form.WindowState != FormWindowState.Normal)
            return false;

        var lp = m.LParam;
        var x = (short)(lp.ToInt32() & 0xFFFF);
        var y = (short)((lp.ToInt32() >> 16) & 0xFFFF);
        var client = form.PointToClient(new Point(x, y));

        var w = form.ClientSize.Width;
        var h = form.ClientSize.Height;
        var b = ResizeBorder;

        if (client.Y < b)
        {
            if (client.X < b) { m.Result = (IntPtr)HTTOPLEFT; return true; }
            if (client.X > w - b) { m.Result = (IntPtr)HTTOPRIGHT; return true; }
            m.Result = (IntPtr)HTTOP;
            return true;
        }
        if (client.Y > h - b)
        {
            if (client.X < b) { m.Result = (IntPtr)HTBOTTOMLEFT; return true; }
            if (client.X > w - b) { m.Result = (IntPtr)HTBOTTOMRIGHT; return true; }
            m.Result = (IntPtr)HTBOTTOM;
            return true;
        }
        if (client.X < b) { m.Result = (IntPtr)HTLEFT; return true; }
        if (client.X > w - b) { m.Result = (IntPtr)HTRIGHT; return true; }

        return false;
    }

    public static void ApplyRoundedRegion(Form form)
    {
        // Disabled — Region was clipping title, tabs, and scroll content at corners.
        form.Region = null;
    }

    private static void EnableRoundCorners(Form form)
    {
        try
        {
            if (!form.IsHandleCreated) return;
            var pref = DWMWCP_ROUND;
            DwmSetWindowAttribute(form.Handle, DWMWA_WINDOW_CORNER_PREFERENCE, ref pref, sizeof(int));
        }
        catch { /* older Windows */ }
    }

    private static void EnableDrag(Form form, Control[] dragRegions)
    {
        Point dragStartScreen = Point.Empty;
        Point formStart = Point.Empty;
        var dragging = false;

        void beginDrag(object? sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left || form.WindowState != FormWindowState.Normal) return;
            dragging = true;
            dragStartScreen = Control.MousePosition;
            formStart = form.Location;
        }

        void moveDrag(object? sender, MouseEventArgs e)
        {
            if (!dragging || e.Button != MouseButtons.Left) return;
            var delta = new Size(Control.MousePosition.X - dragStartScreen.X, Control.MousePosition.Y - dragStartScreen.Y);
            form.Location = new Point(formStart.X + delta.Width, formStart.Y + delta.Height);
        }

        void endDrag(object? sender, EventArgs e) => dragging = false;

        foreach (var panel in dragRegions)
        {
            panel.MouseDown += beginDrag;
            panel.MouseMove += moveDrag;
            panel.MouseUp += endDrag;
            panel.MouseLeave += endDrag;
        }
    }

    private static void DrawOuterBorder(Form form, Graphics g)
    {
        if (form.WindowState != FormWindowState.Normal) return;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var rect = new Rectangle(0, 0, form.Width - 1, form.Height - 1);
        using var path = RoundedRect(rect, CornerRadius);
        using var pen = new Pen(Theme.Stroke, 1f);
        g.DrawPath(pen, path);
    }

    internal static GraphicsPath RoundedRect(Rectangle bounds, int radius)
    {
        var path = new GraphicsPath();
        var d = radius * 2;
        if (d > bounds.Width) d = bounds.Width;
        if (d > bounds.Height) d = bounds.Height;
        path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
        path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
        path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
        path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    [DllImport("dwmapi.dll", PreserveSig = true)]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);
}

internal enum WindowControlKind { Minimize, Maximize, Close }

internal sealed class WindowControlButton : Control
{
    private bool _hover;
    private bool _pressed;
    public WindowControlKind Kind { get; }

    public WindowControlButton(WindowControlKind kind)
    {
        Kind = kind;
        Size = new Size(30, 26);
        Margin = Padding.Empty;
        Cursor = Cursors.Hand;
        SetStyle(
            ControlStyles.AllPaintingInWmPaint
            | ControlStyles.OptimizedDoubleBuffer
            | ControlStyles.UserPaint
            | ControlStyles.SupportsTransparentBackColor,
            true);
        BackColor = Theme.Bg;
    }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; _pressed = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { _pressed = true; Invalidate(); base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { _pressed = false; Invalidate(); base.OnMouseUp(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        if (_hover)
        {
            Color bg = Kind == WindowControlKind.Close
                ? Color.FromArgb(_pressed ? 200 : 160, 220, 70, 90)
                : Color.FromArgb(_pressed ? 70 : 45, Theme.Row);
            using var brush = new SolidBrush(bg);
            g.FillRectangle(brush, 1, 1, Width - 2, Height - 2);
        }

        using var pen = new Pen(_hover ? Theme.Text : Theme.Muted, 1.4f);
        var cx = Width / 2f;
        var cy = Height / 2f;

        switch (Kind)
        {
            case WindowControlKind.Minimize:
                g.DrawLine(pen, cx - 5, cy + 3, cx + 5, cy + 3);
                break;
            case WindowControlKind.Maximize:
                g.DrawRectangle(pen, cx - 4, cy - 4, 8, 8);
                break;
            case WindowControlKind.Close:
                g.DrawLine(pen, cx - 4, cy - 4, cx + 4, cy + 4);
                g.DrawLine(pen, cx + 4, cy - 4, cx - 4, cy + 4);
                break;
        }
    }
}
