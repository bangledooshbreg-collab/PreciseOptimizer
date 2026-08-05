using System.Drawing.Drawing2D;

namespace PreciseOptimizer;

internal static class RoundedPanel
{
    private static readonly HashSet<Control> Clipped = [];
    private static readonly Dictionary<Control, int> ClipRadii = [];

    public static void Attach(Control control, int radius, Color? fillColor = null, Color? cornerBg = null, bool clipRegion = false)
    {
        var fill = fillColor ?? Theme.Panel;
        Color? fixedCorner = cornerBg;
        if (clipRegion)
        {
            Clipped.Add(control);
            ClipRadii[control] = radius;
        }

        void SyncCornerBg() => control.BackColor = fixedCorner ?? control.Parent?.BackColor ?? Theme.Bg;

        control.ParentChanged += (_, _) => SyncCornerBg();
        control.Disposed += (_, _) =>
        {
            Clipped.Remove(control);
            ClipRadii.Remove(control);
        };
        SyncCornerBg();

        GraphicsPath? CreatePath()
        {
            if (control.Width < 4 || control.Height < 4) return null;
            var r = ClipRadii.GetValueOrDefault(control, radius);
            return WindowChrome.RoundedRect(new Rectangle(0, 0, control.Width - 1, control.Height - 1), r);
        }

        void SyncRegion()
        {
            if (!Clipped.Contains(control)) return;
            using var path = CreatePath();
            if (path == null) return;
            var old = control.Region;
            control.Region = new Region(path);
            old?.Dispose();
        }

        control.Resize += (_, _) => SyncRegion();
        control.HandleCreated += (_, _) => SyncRegion();

        control.Paint += (_, e) =>
        {
            if (control.Width < 4 || control.Height < 4) return;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
            using var path = CreatePath();
            if (path == null) return;
            using (var brush = new SolidBrush(fill))
                e.Graphics.FillPath(brush, path);
            using var border = new Pen(Theme.Stroke, 1f);
            e.Graphics.DrawPath(border, path);
        };

        SyncRegion();
    }

    public static void RefreshClip(Control control)
    {
        if (!Clipped.Contains(control) || !control.IsHandleCreated || control.Width < 4 || control.Height < 4)
            return;

        var radius = ClipRadii.GetValueOrDefault(control, 10);
        using var path = WindowChrome.RoundedRect(new Rectangle(0, 0, control.Width - 1, control.Height - 1), radius);
        var old = control.Region;
        control.Region = new Region(path);
        old?.Dispose();
    }
}
