namespace PreciseOptimizer;

internal static class PreciseLogo
{
    private static Image? _logo;
    private static Icon? _icon;

    public static Image Logo
    {
        get
        {
            if (_logo != null) return _logo;
            var path = Path.Combine(AppContext.BaseDirectory, "Assets", "precise-logo.png");
            _logo = File.Exists(path) ? Image.FromFile(path) : new Bitmap(1, 1);
            return _logo;
        }
    }

    public static Icon AppIcon
    {
        get
        {
            if (_icon != null) return _icon;

            try
            {
                var fromExe = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                if (fromExe != null)
                {
                    _icon = (Icon)fromExe.Clone();
                    fromExe.Dispose();
                    return _icon;
                }
            }
            catch { /* fall through */ }

            var path = Path.Combine(AppContext.BaseDirectory, "Assets", "precise-logo.ico");
            if (File.Exists(path))
                _icon = new Icon(path, 32, 32);

            return _icon ?? SystemIcons.Application;
        }
    }

    public static void ApplyTo(Form form) => form.Icon = AppIcon;

    public static void Draw(Graphics g, Rectangle bounds)
    {
        g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
        g.DrawImage(Logo, bounds);
    }
}
