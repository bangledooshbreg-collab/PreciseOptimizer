namespace PreciseOptimizer;

internal sealed class UpdatePromptForm : Form
{
    private readonly ProgressBar _bar;
    private readonly Label _status;
    private readonly RoundedButton _actionBtn;
    private readonly RoundedButton _laterBtn;
    private bool _installing;

    public UpdatePromptForm(UpdateInfo update)
    {
        Text = "Update Available";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = false;
        MinimizeBox = false;
        ClientSize = new Size(420, 210);
        BackColor = Theme.Bg;
        Font = Theme.SubFont;
        ForeColor = Theme.Text;

        Controls.Add(new Label
        {
            Text = $"{UpdateSettings.ProductName} {update.Version} is available.",
            Font = Theme.BoldFont,
            ForeColor = Theme.Text,
            BackColor = Theme.Bg,
            AutoSize = false,
            Location = new Point(20, 16),
            Size = new Size(380, 22),
        });

        Controls.Add(new Label
        {
            Text = $"You have version {AppVersion.Display}.",
            Font = Theme.SmallFont,
            ForeColor = Theme.Muted,
            BackColor = Theme.Bg,
            AutoSize = false,
            Location = new Point(20, 40),
            Size = new Size(380, 18),
        });

        var notes = string.IsNullOrWhiteSpace(update.ReleaseNotes)
            ? "Install the update to get the latest fixes and features."
            : update.ReleaseNotes.Trim();
        if (notes.Length > 220) notes = notes[..217] + "...";

        Controls.Add(new Label
        {
            Text = notes,
            Font = Theme.SmallFont,
            ForeColor = Theme.Muted,
            BackColor = Theme.Bg,
            AutoSize = false,
            Location = new Point(20, 64),
            Size = new Size(380, 48),
        });

        _status = new Label
        {
            Text = " ",
            Font = Theme.SmallFont,
            ForeColor = Theme.Muted,
            BackColor = Theme.Bg,
            AutoSize = false,
            Location = new Point(20, 118),
            Size = new Size(380, 18),
        };
        Controls.Add(_status);

        _bar = new ProgressBar
        {
            Location = new Point(20, 142),
            Size = new Size(380, 8),
            Style = ProgressBarStyle.Continuous,
            Visible = false,
        };
        Controls.Add(_bar);

        _actionBtn = new RoundedButton
        {
            Text = "Install Update",
            FillColor = Theme.Accent,
            HoverColor = Theme.AccentDim,
            TextColor = Theme.BtnTextOnAccent,
            ShowBorder = false,
            Font = Theme.BoldFont,
            Width = 120,
            Height = 34,
            CornerRadius = 10,
            Location = new Point(20, 162),
        };
        _actionBtn.Click += async (_, _) => await InstallAsync(update);
        Controls.Add(_actionBtn);

        _laterBtn = new RoundedButton
        {
            Text = "Later",
            FillColor = Theme.Bg,
            HoverColor = Theme.Row,
            TextColor = Theme.Muted,
            BorderColor = Theme.Stroke,
            ShowBorder = true,
            Font = Theme.SmallFont,
            Width = 80,
            Height = 34,
            CornerRadius = 8,
            Location = new Point(150, 162),
        };
        _laterBtn.Click += (_, _) => Close();
        Controls.Add(_laterBtn);
    }

    private async Task InstallAsync(UpdateInfo update)
    {
        if (_installing) return;
        _installing = true;
        _actionBtn.Enabled = false;
        _laterBtn.Enabled = false;
        _bar.Visible = true;
        _status.Text = "Downloading update...";

        try
        {
            var progress = new Progress<int>(p => _bar.Value = Math.Clamp(p, 0, 100));
            await UpdateChecker.DownloadAndInstallAsync(update, progress);
        }
        catch (Exception ex)
        {
            _status.Text = "Download failed.";
            MessageBox.Show($"Could not download the update.\n\n{ex.Message}", UpdateSettings.ProductName,
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            _actionBtn.Enabled = true;
            _laterBtn.Enabled = true;
            _installing = false;
            _bar.Visible = false;
        }
    }
}
