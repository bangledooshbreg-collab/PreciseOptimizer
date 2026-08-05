namespace PreciseOptimizer;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        Application.ThreadException += (_, e) =>
            MessageBox.Show(e.Exception.Message, "Precise Optimizer", MessageBoxButtons.OK, MessageBoxIcon.Error);
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
        {
            if (e.ExceptionObject is Exception ex)
                MessageBox.Show(ex.Message, "Precise Optimizer", MessageBoxButtons.OK, MessageBoxIcon.Error);
        };

        if (!AdminPrompt.PromptIfNeeded(args))
            return;

        Application.Run(new MainForm());
    }
}
