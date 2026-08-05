namespace PreciseOptimizer;

internal static class UiFade
{
    private static double EaseOutCubic(double t) => 1 - Math.Pow(1 - t, 3);

    public static void AnimateFormOpacity(Form form, double from, double to, int durationMs, Action? onComplete = null)
    {
        form.Opacity = from;
        var timer = new System.Windows.Forms.Timer { Interval = 16 };
        var start = Environment.TickCount64;
        timer.Tick += (_, _) =>
        {
            var t = (Environment.TickCount64 - start) / (double)durationMs;
            if (t >= 1)
            {
                timer.Stop();
                timer.Dispose();
                form.Opacity = to;
                onComplete?.Invoke();
                return;
            }

            form.Opacity = from + (to - from) * EaseOutCubic(t);
        };
        timer.Start();
    }
}
