using System.Diagnostics;
using System.Security.Principal;

namespace PreciseOptimizer;

internal static class AdminPrompt
{
    public static bool IsElevated()
    {
        try
        {
            using var identity = WindowsIdentity.GetCurrent();
            var principal = new WindowsPrincipal(identity);
            return principal.IsInRole(WindowsBuiltInRole.Administrator);
        }
        catch { return false; }
    }

    /// <returns>True if app should continue; false if relaunching as admin or user cancelled.</returns>
    public static bool PromptIfNeeded(string[] args)
    {
        if (IsElevated() || args.Contains("--no-admin-prompt", StringComparer.OrdinalIgnoreCase))
            return true;

        var choice = MessageBox.Show(
            "Run Precise Optimizer as Administrator?\n\n" +
            "Choose Yes for full optimizations (HAGS, RAM trim, etc.).\n" +
            "Choose No to continue as a standard user.",
            "Precise Optimizer",
            MessageBoxButtons.YesNoCancel,
            MessageBoxIcon.Question);

        if (choice == DialogResult.Cancel)
            return false;

        if (choice == DialogResult.Yes)
        {
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = Application.ExecutablePath,
                    Arguments = "--no-admin-prompt",
                    UseShellExecute = true,
                    Verb = "runas",
                });
            }
            catch
            {
                MessageBox.Show("Administrator elevation was cancelled.", "Precise Optimizer",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            return false;
        }

        return true;
    }
}
