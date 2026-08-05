namespace PreciseOptimizer;

internal sealed class MainForm : Form
{
    private readonly Dictionary<string, ToggleSwitch> _toggles = new();
    private readonly Dictionary<string, SidebarButton> _navButtons = new();
    private readonly Panel _contentHost;
    private readonly Panel _footer;
    private readonly Panel _homePage;
    private Panel? _resourcesPage;
    private Panel? _tweaksPage;
    private Panel? _systemPage;
    private Panel? _logPage;
    private Panel? _presetsPage;
    private ScrollContainer? _presetsScroll;
    private Panel? _presetsScrollInner;
    private readonly List<GamePresetCard> _presetCards = new();
    private string? _selectedPresetId;
    private ScrollContainer? _tweaksScroll;
    private Panel? _tweaksScrollInner;
    private ScrollContainer? _systemScroll;
    private Panel? _systemScrollInner;
    private TextBox? _sysBox;
    private ThemedLogBox? _logBox;
    private readonly RoundedButton _applyBtn;
    private readonly PageHeaderControl _pageHeader;
    private readonly SystemMonitor _monitor = new();
    private readonly System.Windows.Forms.Timer _monitorTimer = new() { Interval = 1000 };

    private string _activeNav = "";

    // Home widgets
    private MetricRingControl? _homeCpuRing;
    private MetricRingControl? _homeGpuRing;
    private MetricRingControl? _homeRamRing;
    private LineChartControl? _homeTempChart;
    private DiskUsageControl? _homeDisk;
    private StatCard? _statCpuTemp;
    private StatCard? _statGpuTemp;
    private StatCard? _statRamUsed;

    // Resources widgets
    private LineChartControl? _resCpuChart;
    private LineChartControl? _resRamChart;
    private LineChartControl? _resDiskChart;
    private LineChartControl? _resNetChart;
    private Panel? _processListHost;
    private ScrollContainer? _processScroll;

    private readonly Dictionary<string, Panel> _tweakCategoryCards = new();
    private string _activeTweakCategory = "Performance";

    private static readonly string[] CategoryOrder =
        ["Performance", "Gaming", "CPU", "GPU", "Network", "Cleanup", "Advanced"];

    protected override CreateParams CreateParams
    {
        get
        {
            const int CS_DROPSHADOW = 0x00020000;
            var cp = base.CreateParams;
            cp.ClassStyle |= CS_DROPSHADOW;
            return cp;
        }
    }

    protected override void WndProc(ref Message m)
    {
        const int WM_NCHITTEST = 0x0084;
        if (m.Msg == WM_NCHITTEST && WindowChrome.ProcessHitTest(this, ref m))
            return;
        base.WndProc(ref m);
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        var scroll = GetActiveScroll();
        if (scroll != null)
            ScrollBy(scroll, e.Delta);
        base.OnMouseWheel(e);
    }

    private ScrollContainer? GetActiveScroll()
    {
        if (_tweaksPage?.Visible == true && _tweaksScroll != null) return _tweaksScroll;
        if (_presetsPage?.Visible == true && _presetsScroll != null) return _presetsScroll;
        if (_systemPage?.Visible == true && _systemScroll != null) return _systemScroll;
        if (_resourcesPage?.Visible == true) return _processScroll;
        return null;
    }

    private static void ScrollBy(ScrollContainer scroll, int delta) => scroll.ScrollBy(delta);

    private static bool IsTweakCategory(string name) => CategoryOrder.Contains(name);

    private void AddNavButton(Panel navHost, string name)
    {
        var btn = new SidebarButton(name, NavIconFor(name)) { Dock = DockStyle.Top };
        btn.Click += (_, _) => ShowPage(name);
        navHost.Controls.Add(btn);
        _navButtons[name] = btn;
    }

    private static NavIcon NavIconFor(string name) => name switch
    {
        "Home" => NavIcon.Home,
        "Resources" => NavIcon.Activity,
        "Game Presets" => NavIcon.Sparkles,
        "Performance" => NavIcon.Bolt,
        "Gaming" => NavIcon.Gamepad,
        "CPU" => NavIcon.Cpu,
        "GPU" => NavIcon.Gpu,
        "Network" => NavIcon.Wifi,
        "Cleanup" => NavIcon.Trash,
        "Advanced" => NavIcon.Sliders,
        "System" => NavIcon.Monitor,
        "Log" => NavIcon.Info,
        _ => NavIcon.Home,
    };

    private static TableLayoutPanel MakeFillGrid(int rows, int cols)
    {
        var t = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = Theme.Bg,
            ColumnCount = cols,
            RowCount = rows,
            Padding = new Padding(6),
            Margin = new Padding(0),
        };
        for (var c = 0; c < cols; c++)
            t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / cols));
        for (var r = 0; r < rows; r++)
            t.RowStyles.Add(new RowStyle(SizeType.Percent, 100f / rows));
        return t;
    }

    private static Panel MakeCardPanel()
    {
        var p = new Panel { Dock = DockStyle.Fill, Margin = new Padding(6) };
        RoundedPanel.Attach(p, 12, Theme.Panel, Theme.Bg);
        return p;
    }

    public MainForm()
    {
        Text = "Precise Optimizer";
        PreciseLogo.ApplyTo(this);
        Size = new Size(1100, 720);
        MinimumSize = new Size(960, 640);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Theme.Bg;
        Font = Theme.SubFont;
        ForeColor = Theme.Text;
        DoubleBuffered = true;
        Opacity = 0;

        // TableLayoutPanel avoids SplitContainer SplitterDistance crashes on startup.
        var shell = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Theme.Bg,
            Padding = Padding.Empty,
            Margin = Padding.Empty,
        };
        shell.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 248));
        shell.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        shell.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
        Controls.Add(shell);

        var sidebar = BuildSidebar(out var titleDrag);
        sidebar.Dock = DockStyle.Fill;
        shell.Controls.Add(sidebar, 0, 0);

        var main = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Bg };
        shell.Controls.Add(main, 1, 0);

        _contentHost = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Bg, Padding = new Padding(24, 16, 24, 16) };
        main.Controls.Add(_contentHost);

        _footer = new Panel { Dock = DockStyle.Bottom, Height = 62, BackColor = Theme.Bg, Padding = new Padding(20, 13, 20, 13), Visible = false };
        _footer.Paint += (_, e) =>
        {
            using var pen = new Pen(Theme.Stroke, 1f);
            e.Graphics.DrawLine(pen, 0, 0, _footer.Width, 0);
        };
        main.Controls.Add(_footer);

        var footerBar = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = Theme.Bg,
            ColumnCount = 2,
            RowCount = 1,
            Margin = Padding.Empty,
            Padding = Padding.Empty,
        };
        footerBar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        footerBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        footerBar.RowStyles.Add(new RowStyle(SizeType.Absolute, 34f));
        _footer.Controls.Add(footerBar);

        _applyBtn = MakePrimaryButton("Apply Selected");
        _applyBtn.Margin = Padding.Empty;
        _applyBtn.Anchor = AnchorStyles.None;
        _applyBtn.Click += (_, _) => OnApply();
        footerBar.Controls.Add(_applyBtn, 0, 0);

        var flow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            AutoSize = false,
            BackColor = Theme.Bg,
            Margin = Padding.Empty,
            Padding = new Padding(0, 1, 0, 1),
        };
        footerBar.Controls.Add(flow, 1, 0);
        foreach (var (text, handler) in new (string, EventHandler)[]
        {
            ("Refresh", (_, _) => RefreshSystem()),
            ("Restore", (_, _) => OnRestore()),
            ("Clear All", (_, _) => SetAllToggles(false)),
            ("Select All", (_, _) => SetAllToggles(true)),
        })
        {
            var btn = MakeGhostButton(text);
            btn.Margin = new Padding(6, 0, 0, 0);
            btn.Click += handler;
            flow.Controls.Add(btn);
        }

        var topBar = new Panel { Dock = DockStyle.Top, Height = 118, BackColor = Theme.Bg, Padding = new Padding(8, 6, 4, 10) };

        _pageHeader = new PageHeaderControl { Dock = DockStyle.Fill };
        topBar.Controls.Add(_pageHeader);
        main.Controls.Add(topBar);

        var winControls = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            AutoSize = true,
            BackColor = Theme.Bg,
            Padding = Padding.Empty,
            Margin = Padding.Empty,
        };
        topBar.Controls.Add(winControls);

        var closeBtn = new WindowControlButton(WindowControlKind.Close);
        closeBtn.Click += (_, _) => Close();
        winControls.Controls.Add(closeBtn);

        var maxBtn = new WindowControlButton(WindowControlKind.Maximize);
        maxBtn.Click += (_, _) => WindowState = WindowState == FormWindowState.Maximized ? FormWindowState.Normal : FormWindowState.Maximized;
        winControls.Controls.Add(maxBtn);

        var minBtn = new WindowControlButton(WindowControlKind.Minimize);
        minBtn.Click += (_, _) => WindowState = FormWindowState.Minimized;
        winControls.Controls.Add(minBtn);

        winControls.Controls.Add(new Label
        {
            Text = TweakEngine.IsAdmin() ? "Admin" : "Standard",
            Font = Theme.SmallFont,
            ForeColor = TweakEngine.IsAdmin() ? Theme.Accent : Theme.Muted,
            BackColor = Theme.Row,
            AutoSize = true,
            Padding = new Padding(8, 4, 8, 4),
            Margin = new Padding(0, 2, 10, 0),
        });

        WindowChrome.Apply(this, titleDrag, topBar);

        _homePage = BuildHomePage();
        _contentHost.Controls.Add(_homePage);

        ShowPage("Home");

        _monitorTimer.Tick += (_, _) => UpdateMonitoring();
        Shown += (_, _) =>
        {
            UiFade.AnimateFormOpacity(this, 0, 1, 280);
            Task.Run(() =>
            {
                try { _monitor.Initialize(); } catch { /* perf counters optional */ }
            }).ContinueWith(_ =>
            {
                if (IsDisposed) return;
                BeginInvoke(() =>
                {
                    _monitorTimer.Start();
                    WriteLog("Precise Optimizer ready.");
                });
            }, TaskScheduler.Default);

            if (UpdateChecker.ShouldCheck(Environment.GetCommandLineArgs()))
                _ = CheckForUpdatesAsync();
        };
        FormClosed += (_, _) => { _monitorTimer.Stop(); _monitor.Dispose(); };
    }

    private async Task CheckForUpdatesAsync()
    {
        try
        {
            await Task.Delay(1200);
            if (IsDisposed) return;

            var update = await UpdateChecker.CheckForUpdateAsync();
            if (update == null || IsDisposed) return;

            BeginInvoke(() =>
            {
                if (IsDisposed) return;
                using var dlg = new UpdatePromptForm(update);
                dlg.ShowDialog(this);
            });
        }
        catch
        {
            /* updates are optional */
        }
    }

    private void AddPage(Panel page)
    {
        _contentHost.Controls.Add(page);
        page.SendToBack();
        _homePage.SendToBack();
    }

    private void EnsureResourcesPage()
    {
        if (_resourcesPage != null) return;
        _resourcesPage = BuildResourcesPage();
        AddPage(_resourcesPage);
    }

    private void EnsureTweaksPage()
    {
        if (_tweaksPage != null) return;
        _tweaksPage = BuildTweaksPage(out _tweaksScroll, out _tweaksScrollInner);
        AddPage(_tweaksPage);
    }

    private void EnsureSystemPage()
    {
        if (_systemPage != null) return;
        _systemPage = BuildSystemPage(out _systemScroll, out _systemScrollInner, out _sysBox);
        AddPage(_systemPage);
    }

    private void EnsureLogPage()
    {
        if (_logPage != null) return;
        _logPage = BuildLogPage(out _logBox);
        AddPage(_logPage);
    }

    private void EnsurePresetsPage()
    {
        if (_presetsPage != null) return;
        _presetsPage = BuildPresetsPage(out _presetsScroll, out _presetsScrollInner);
        AddPage(_presetsPage);
    }

    private void EnsurePageFor(string name)
    {
        if (IsTweakCategory(name))
        {
            EnsureTweaksPage();
            return;
        }

        switch (name)
        {
            case "Home": break;
            case "Resources": EnsureResourcesPage(); break;
            case "Game Presets": EnsurePresetsPage(); break;
            case "System": EnsureSystemPage(); break;
            case "Log": EnsureLogPage(); break;
        }
    }

    private Panel BuildSidebar(out Control titleDrag)
    {
        var sidebar = new Panel { BackColor = Theme.Sidebar, Padding = new Padding(14, 20, 14, 14), Dock = DockStyle.Fill };
        sidebar.Paint += (_, e) =>
        {
            using var pen = new Pen(Theme.Stroke, 1f);
            e.Graphics.DrawLine(pen, sidebar.Width - 1, 0, sidebar.Width - 1, sidebar.Height);
        };

        var brand = new BrandHeader();
        titleDrag = brand;

        var navHost = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Sidebar, AutoScroll = true, Padding = new Padding(0, 4, 0, 4) };

        sidebar.Controls.Add(navHost);
        sidebar.Controls.Add(brand);

        foreach (var name in new[] { "Log", "System" })
            AddNavButton(navHost, name);

        foreach (var category in CategoryOrder.AsEnumerable().Reverse())
            AddNavButton(navHost, category);

        navHost.Controls.Add(MakeNavSectionLabel("TWEAKS"));

        AddNavButton(navHost, "Game Presets");
        AddNavButton(navHost, "Resources");
        AddNavButton(navHost, "Home");

        navHost.Controls.Add(MakeNavSectionLabel("MENU"));

        return sidebar;
    }

    private static Label MakeNavSectionLabel(string text) => new()
    {
        Text = text,
        Font = Theme.SectionFont,
        ForeColor = Theme.Dim,
        BackColor = Theme.Sidebar,
        Dock = DockStyle.Top,
        Height = 28,
        Padding = new Padding(10, 10, 0, 4),
    };

    private Panel BuildHomePage()
    {
        var page = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Bg };

        var grid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 2,
            BackColor = Theme.Bg,
            Padding = new Padding(0),
            Margin = new Padding(0),
        };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.34f));
        grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 172));
        grid.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        page.Controls.Add(grid);

        _homeCpuRing = new MetricRingControl { Title = "CPU Usage", Dock = DockStyle.Fill, Margin = new Padding(6) };
        _homeGpuRing = new MetricRingControl { Title = "GPU Usage", Dock = DockStyle.Fill, Margin = new Padding(6) };
        _homeRamRing = new MetricRingControl { Title = "RAM Usage", Dock = DockStyle.Fill, Margin = new Padding(6) };
        grid.Controls.Add(_homeCpuRing, 0, 0);
        grid.Controls.Add(_homeGpuRing, 1, 0);
        grid.Controls.Add(_homeRamRing, 2, 0);

        _homeTempChart = new LineChartControl { Title = "Temperature Monitor", Dock = DockStyle.Fill, Margin = new Padding(6) };
        grid.Controls.Add(_homeTempChart, 0, 1);
        grid.SetColumnSpan(_homeTempChart, 2);

        var rightCol = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = Theme.Bg,
            Margin = new Padding(0),
            Padding = new Padding(0),
        };
        rightCol.RowStyles.Add(new RowStyle(SizeType.Percent, 48));
        rightCol.RowStyles.Add(new RowStyle(SizeType.Percent, 52));

        _homeDisk = new DiskUsageControl { Dock = DockStyle.Fill, Margin = new Padding(6) };
        var statsCard = MakeCardPanel();
        statsCard.Controls.Add(new Label
        {
            Text = "Quick Stats",
            Font = Theme.BoldFont,
            ForeColor = Theme.Text,
            BackColor = Theme.Panel,
            Location = new Point(16, 14),
            AutoSize = true,
        });
        _statCpuTemp = new StatCard { Label = "CPU Temp", Value = "--", Location = new Point(16, 46), Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right, Width = 160 };
        _statGpuTemp = new StatCard { Label = "GPU Temp", Value = "--", Location = new Point(16, 82), Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right, Width = 160 };
        _statRamUsed = new StatCard { Label = "RAM Used", Value = "--", Location = new Point(16, 118), Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right, Width = 160 };
        statsCard.Controls.AddRange([_statCpuTemp, _statGpuTemp, _statRamUsed]);

        rightCol.Controls.Add(_homeDisk, 0, 0);
        rightCol.Controls.Add(statsCard, 0, 1);
        grid.Controls.Add(rightCol, 2, 1);

        return page;
    }

    private Panel BuildResourcesPage()
    {
        var page = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Bg, Visible = false };

        var grid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = Theme.Bg,
            Padding = new Padding(0),
            Margin = new Padding(0),
        };
        grid.RowStyles.Add(new RowStyle(SizeType.Percent, 58));
        grid.RowStyles.Add(new RowStyle(SizeType.Percent, 42));
        page.Controls.Add(grid);

        var charts = MakeFillGrid(2, 2);
        charts.Margin = new Padding(0);
        _resCpuChart = new LineChartControl { Title = "CPU", Dock = DockStyle.Fill };
        _resRamChart = new LineChartControl { Title = "Memory", Dock = DockStyle.Fill };
        _resDiskChart = new LineChartControl { Title = "Disk", Dock = DockStyle.Fill };
        _resNetChart = new LineChartControl { Title = "Network", Dock = DockStyle.Fill };
        charts.Controls.Add(_resCpuChart, 0, 0);
        charts.Controls.Add(_resRamChart, 1, 0);
        charts.Controls.Add(_resDiskChart, 0, 1);
        charts.Controls.Add(_resNetChart, 1, 1);
        grid.Controls.Add(charts, 0, 0);

        _processListHost = MakeCardPanel();
        _processListHost.Padding = new Padding(16, 14, 16, 14);
        _processListHost.Controls.Add(new Label
        {
            Text = "Top Processes",
            Font = Theme.BoldFont,
            ForeColor = Theme.Text,
            BackColor = Theme.Panel,
            Dock = DockStyle.Top,
            Height = 32,
            Margin = new Padding(0, 0, 0, 4),
        });

        _processScroll = new ScrollContainer(8) { Dock = DockStyle.Fill, BackColor = Theme.Panel };
        _processScroll.Content.BackColor = Theme.Panel;
        HookMouseWheel(_processScroll);
        _processListHost.Controls.Add(_processScroll);
        grid.Controls.Add(_processListHost, 0, 1);

        return page;
    }

    private Panel BuildPresetsPage(out ScrollContainer scroll, out Panel scrollInner)
    {
        var page = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Bg, Visible = false };

        scroll = new ScrollContainer(12, 18) { Dock = DockStyle.Fill };
        scrollInner = scroll.Content;
        page.Controls.Add(scroll);

        scrollInner.Controls.Add(new Label
        {
            Text = "Pick your game — we'll select the best optimizations. Click Apply Selected when ready.",
            Font = Theme.SmallFont,
            ForeColor = Theme.Muted,
            BackColor = Theme.Bg,
            Location = new Point(0, 0),
            AutoSize = false,
            Width = 600,
            Height = 32,
        });

        foreach (var preset in GamePresets.All)
        {
            var card = new GamePresetCard(preset);
            card.PresetClicked += (_, _) => SelectGamePreset(preset);
            _presetCards.Add(card);
            scrollInner.Controls.Add(card);

            GameIconLoader.Load(preset, img => card.Icon = img, card);
        }

        scroll.Resize += (_, _) => LayoutPresetCards();
        HookMouseWheel(scroll);
        return page;
    }

    private void LayoutPresetCards()
    {
        if (_presetsScrollInner == null || _presetsScroll == null) return;

        const int cols = 3;
        const int gap = 10;
        const int top = 36;
        var innerW = _presetsScrollInner.Width;
        if (innerW <= 0) return;

        var cardW = Math.Max(180, (innerW - gap * (cols - 1)) / cols);
        var x = 0;
        var y = top;
        var col = 0;

        foreach (var card in _presetCards)
        {
            card.Width = cardW;
            card.Location = new Point(x, y);
            col++;
            if (col >= cols)
            {
                col = 0;
                x = 0;
                y += card.Height + gap;
            }
            else
            {
                x += cardW + gap;
            }
        }

        if (col > 0) y += _presetCards[0].Height + gap;
        _presetsScroll.SetContentHeight(Math.Max(y, 1));
        _presetsScroll.Sync();
    }

    private void SelectGamePreset(GamePreset preset)
    {
        EnsureTweaksPage();
        SetAllToggles(false);
        foreach (var id in preset.TweakIds)
        {
            if (_toggles.TryGetValue(id, out var toggle))
                toggle.Checked = true;
        }
        SaveToggles();
        _selectedPresetId = preset.Id;

        foreach (var card in _presetCards)
            card.Selected = card.PresetId == preset.Id;
    }

    private Panel BuildTweaksPage(out ScrollContainer scroll, out Panel scrollInner)
    {
        var page = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Bg, Visible = false };

        scroll = new ScrollContainer(12, 18) { Dock = DockStyle.Fill };
        page.Controls.Add(scroll);
        scrollInner = scroll.Content;

        var state = TweakEngine.LoadToggleState();

        foreach (var category in CategoryOrder)
        {
            var tweaks = TweakEngine.Catalog.Where(t => t.Category == category).ToList();
            if (tweaks.Count == 0) continue;

            var card = BuildTweakCategoryCard(tweaks, state);
            card.Visible = false;
            _tweakCategoryCards[category] = card;
            scrollInner.Controls.Add(card);
        }

        ShowTweakCategory(CategoryOrder[0]);
        scroll.Resize += (_, _) => LayoutTweakCards();
        HookMouseWheel(scroll);
        return page;
    }

    private Panel BuildTweakCategoryCard(List<TweakDefinition> tweaks, Dictionary<string, bool> state)
    {
        const int rowH = 62;
        const int headerH = 28;
        var cardH = headerH + tweaks.Count * rowH + 16;

        var card = new Panel { BackColor = Theme.Bg, Tag = "card" };
        RoundedPanel.Attach(card, 10, Theme.Panel, Theme.Bg, clipRegion: true);

        card.Controls.Add(new Label
        {
            Text = tweaks[0].Category.ToUpperInvariant(),
            Font = Theme.SectionFont,
            ForeColor = Theme.Dim,
            BackColor = Color.Transparent,
            Location = new Point(14, 10),
            AutoSize = true,
        });

        var localY = headerH;
        foreach (var tweak in tweaks)
        {
            var row = BuildTweakRow(tweak, state, rowH);
            row.Location = new Point(0, localY);
            row.Tag = rowH;
            card.Controls.Add(row);
            localY += rowH;
        }

        card.Height = cardH;
        return card;
    }

    private void ShowTweakCategory(string category)
    {
        if (!_tweakCategoryCards.ContainsKey(category)) return;
        _activeTweakCategory = category;
        foreach (var (name, card) in _tweakCategoryCards)
            card.Visible = name == category;
        LayoutTweakCards();
        _tweaksScroll?.ResetScroll();
    }

    private Panel BuildTweakRow(TweakDefinition tweak, Dictionary<string, bool> state, int height)
    {
        var row = new Panel { Height = height, BackColor = Theme.Panel };
        row.Paint += (_, e) =>
        {
            using var pen = new Pen(Theme.Stroke, 1f);
            e.Graphics.DrawLine(pen, 14, row.Height - 1, row.Width - 14, row.Height - 1);
        };

        var title = new Label
        {
            Text = tweak.Label,
            Font = Theme.BoldFont,
            ForeColor = Theme.Text,
            BackColor = Color.Transparent,
            Location = new Point(14, 10),
            AutoSize = true,
        };
        row.Controls.Add(title);

        if (tweak.RequiresAdmin)
        {
            row.Controls.Add(new Label
            {
                Text = "ADMIN",
                Font = new Font("Segoe UI", 7F, FontStyle.Bold),
                ForeColor = Theme.Accent,
                BackColor = Color.FromArgb(40, 36, 64),
                AutoSize = true,
                Location = new Point(title.Right + 8, 12),
                Padding = new Padding(5, 2, 5, 2),
            });
        }

        var desc = new Label
        {
            Text = tweak.Description,
            Font = Theme.SmallFont,
            ForeColor = Theme.Muted,
            BackColor = Color.Transparent,
            Location = new Point(14, tweak.RequiresAdmin ? 34 : 30),
            Height = 22,
            AutoEllipsis = true,
        };
        row.Controls.Add(desc);

        var toggle = new ToggleSwitch
        {
            Checked = state.GetValueOrDefault(tweak.Id, tweak.DefaultOn),
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
        };
        toggle.CheckedChanged += (_, _) => SaveToggles();
        row.Controls.Add(toggle);
        _toggles[tweak.Id] = toggle;

        row.Resize += (_, _) =>
        {
            desc.Width = row.Width - 80;
            toggle.Location = new Point(row.Width - toggle.Width - 14, (row.Height - toggle.Height) / 2);
        };

        return row;
    }

    private void LayoutTweakCards()
    {
        if (_tweaksScrollInner == null || _tweaksScroll == null) return;
        if (!_tweakCategoryCards.TryGetValue(_activeTweakCategory, out var card)) return;
        var w = _tweaksScrollInner.Width;
        card.Location = new Point(0, 8);
        card.Width = Math.Max(120, w - 10);
        if (card.Tag as string == "card")
            RoundedPanel.RefreshClip(card);
        foreach (Control child in card.Controls)
        {
            if (child is Panel row && row.Tag is int)
            {
                row.Width = card.Width;
                var toggle = row.Controls.OfType<ToggleSwitch>().FirstOrDefault();
                if (toggle != null)
                    toggle.Location = new Point(row.Width - toggle.Width - 14, (row.Height - toggle.Height) / 2);
                var desc = row.Controls.OfType<Label>().LastOrDefault(l => l.ForeColor == Theme.Muted);
                if (desc != null) desc.Width = row.Width - 72;
            }
        }
        _tweaksScroll.SetContentHeight(card.Height + 16);
        _tweaksScroll.Sync();
    }

    private Panel BuildSystemPage(out ScrollContainer scroll, out Panel inner, out TextBox sysBox)
    {
        var page = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Bg, Visible = false };

        scroll = new ScrollContainer(0) { Dock = DockStyle.Fill };
        page.Controls.Add(scroll);
        inner = scroll.Content;
        HookMouseWheel(scroll);

        var stack = new Panel { Dock = DockStyle.Top, AutoSize = true, BackColor = Theme.Bg, Width = 800 };
        inner.Controls.Add(stack);

        var sysCard = MakeCardPanel();
        sysCard.Dock = DockStyle.Top;
        sysCard.Height = 300;
        sysCard.Padding = new Padding(20, 16, 20, 16);
        stack.Controls.Add(sysCard);

        sysCard.Controls.Add(new Label
        {
            Text = "SYSTEM INFO",
            Font = Theme.SectionFont,
            ForeColor = Theme.Dim,
            BackColor = Theme.Panel,
            Location = new Point(20, 16),
            AutoSize = true,
        });

        sysBox = new TextBox
        {
            Multiline = true,
            ReadOnly = true,
            BorderStyle = BorderStyle.None,
            BackColor = Theme.LogBg,
            ForeColor = Theme.Text,
            Font = Theme.MonoFont,
            Location = new Point(20, 44),
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
            Height = 230,
            ScrollBars = ScrollBars.None,
            WordWrap = true,
        };
        sysCard.Controls.Add(sysBox);

        var tips = MakeCardPanel();
        tips.Dock = DockStyle.Top;
        tips.Height = 220;
        tips.Padding = new Padding(20, 16, 20, 16);
        tips.Margin = new Padding(0, 12, 0, 0);
        stack.Controls.Add(tips);

        tips.Controls.Add(new Label
        {
            Text = "BIGGEST FPS WINS",
            Font = Theme.SectionFont,
            ForeColor = Theme.Dim,
            BackColor = Theme.Panel,
            Location = new Point(20, 16),
            AutoSize = true,
        });
        tips.Controls.Add(new Label
        {
            Text =
                "• Lower in-game shadows and VRAM-heavy settings\r\n" +
                "• Update GPU drivers · close Discord / Xbox / GeForce overlays\r\n" +
                "• Game EXE → Compatibility → Disable fullscreen optimizations\r\n" +
                "• Windows Graphics → set game to High performance GPU\r\n" +
                "• Run as Administrator for CPU/GPU registry tweaks",
            ForeColor = Theme.Muted,
            BackColor = Theme.Panel,
            Location = new Point(20, 44),
            AutoSize = true,
            MaximumSize = new Size(900, 0),
            Font = Theme.SubFont,
        });

        var stackPanel = stack;
        var contentPanel = inner;
        var scroller = scroll;
        var box = sysBox;

        void LayoutSystem()
        {
            box.Width = sysCard.Width - 40;
            stackPanel.Width = contentPanel.Width;
            scroller.SetContentHeight(stackPanel.Height + 16);
        }

        scroll.Resize += (_, _) => LayoutSystem();
        stack.Resize += (_, _) => LayoutSystem();
        return page;
    }

    private Panel BuildLogPage(out ThemedLogBox logBox)
    {
        var page = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Bg, Visible = false };
        var card = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Panel, Padding = new Padding(14, 12, 14, 12) };
        RoundedPanel.Attach(card, 10, Theme.Panel, Theme.Bg);
        page.Controls.Add(card);

        card.Controls.Add(new Label
        {
            Text = "LOG",
            Font = Theme.SectionFont,
            ForeColor = Theme.Dim,
            BackColor = Theme.Panel,
            Dock = DockStyle.Top,
            Height = 22,
        });

        logBox = new ThemedLogBox();
        card.Controls.Add(logBox);
        return page;
    }

    private static void HookMouseWheel(ScrollContainer scroll)
    {
        void OnWheel(object? s, MouseEventArgs e) => ScrollBy(scroll, e.Delta);
        scroll.MouseEnter += (_, _) => scroll.Focus();
        scroll.Content.MouseEnter += (_, _) => scroll.Focus();
        scroll.MouseWheel += OnWheel;
        scroll.Content.MouseWheel += OnWheel;
    }

    private void ShowPage(string name)
    {
        if (name == _activeNav) return;

        EnsurePageFor(name);
        var tweakCategory = IsTweakCategory(name);

        _homePage.Visible = name == "Home";
        if (_resourcesPage != null) _resourcesPage.Visible = name == "Resources";
        if (_presetsPage != null) _presetsPage.Visible = name == "Game Presets";
        if (_tweaksPage != null) _tweaksPage.Visible = tweakCategory;
        if (_systemPage != null) _systemPage.Visible = name == "System";
        if (_logPage != null) _logPage.Visible = name == "Log";
        _footer.Visible = tweakCategory || name == "Game Presets";

        var title = name switch
        {
            "Home" => "Dashboard",
            "Resources" => "System Resources",
            "Game Presets" => "Game Presets",
            _ when tweakCategory => "Optimizations",
            "System" => "System Info",
            _ => name,
        };
        var breadcrumb = tweakCategory ? name : title;
        var subtitle = name switch
        {
            "Home" => "System Overview",
            "Resources" => "Real-time performance monitoring",
            "Game Presets" => "Recommended settings per game · click a game, then Apply Selected",
            _ when tweakCategory => $"{name} tweaks · Apply Selected",
            "System" => "Hardware and Windows status",
            "Log" => "Apply and restore history",
            _ => "Activity log",
        };
        _pageHeader.SetPage(breadcrumb, title, subtitle, NavIconFor(name));

        foreach (var (nav, btn) in _navButtons)
            btn.Selected = nav == name;

        if (tweakCategory)
        {
            ShowTweakCategory(name);
            if (_tweaksScrollInner != null && _tweaksScrollInner.Width <= 0)
                BeginInvoke(LayoutTweakCards);
        }
        if (name == "Game Presets")
        {
            if (_presetsScrollInner != null && _presetsScrollInner.Width <= 0)
                BeginInvoke(LayoutPresetCards);
            else
                LayoutPresetCards();
            _presetsScroll?.ResetScroll();
        }
        if (name == "System") { RefreshSystem(); _systemScroll?.ResetScroll(); _systemScroll?.Sync(); }
        if (name == "Resources") { _processScroll?.ResetScroll(); UpdateProcessList(); _processScroll?.Sync(); }

        _activeNav = name;
    }

    private void UpdateMonitoring()
    {
        if (InvokeRequired) { BeginInvoke(UpdateMonitoring); return; }
        try { _monitor.Sample(); } catch { return; }

        _homeCpuRing!.Value = _monitor.CpuUsage;
        _homeGpuRing!.Value = _monitor.GpuUsage;
        _homeRamRing!.Value = _monitor.RamUsagePercent;
        _homeCpuRing.Subtitle = $"Avg {_monitor.CpuUsage:0}%";
        _homeGpuRing.Subtitle = _monitor.GpuAvailable ? $"Avg {_monitor.GpuUsage:0}%" : "GPU monitoring unavailable";
        _homeRamRing.Subtitle = $"{_monitor.RamUsedGb:0.#} / {_monitor.RamTotalGb:0.#} GB";
        _homeCpuRing.Invalidate();
        _homeGpuRing.Invalidate();
        _homeRamRing.Invalidate();

        _homeDisk!.UsedGb = _monitor.DiskUsedGb;
        _homeDisk.TotalGb = _monitor.DiskTotalGb;
        _homeDisk.Percent = _monitor.DiskTotalGb > 0 ? _monitor.DiskUsedGb / _monitor.DiskTotalGb * 100 : 0;
        _homeDisk.Invalidate();

        var temp = _monitor.CpuTempC ?? _monitor.GpuTempC ?? 0;
        _homeTempChart!.PushValue(temp > 0 ? Math.Min(temp, 100) : _monitor.CpuUsage);
        _homeTempChart.CurrentLabel = _monitor.CpuTempC.HasValue ? $"Current {_monitor.CpuTempC}°C" : "CPU load";

        _statCpuTemp!.Value = _monitor.CpuTempC.HasValue ? $"{_monitor.CpuTempC}°C" : "N/A";
        _statGpuTemp!.Value = _monitor.GpuTempC.HasValue ? $"{_monitor.GpuTempC}°C" : "N/A";
        _statRamUsed!.Value = $"{_monitor.RamUsedGb:0.#} GB";
        _statCpuTemp.Invalidate();
        _statGpuTemp.Invalidate();
        _statRamUsed.Invalidate();

        if (_resCpuChart != null)
        {
            _resCpuChart.PushValue(_monitor.CpuUsage);
            _resCpuChart.CurrentLabel = $"{_monitor.CpuUsage:0}%";
            _resRamChart!.PushValue(_monitor.RamUsagePercent);
            _resRamChart.CurrentLabel = $"{_monitor.RamUsagePercent:0}%";
            _resDiskChart!.PushValue(_monitor.DiskUsagePercent);
            _resDiskChart.CurrentLabel = $"{_monitor.DiskUsagePercent:0}%";
            var netPct = Math.Min(100, _monitor.NetworkMbps / 10.0);
            _resNetChart!.PushValue(netPct);
            _resNetChart.CurrentLabel = $"{_monitor.NetworkMbps:0.#} Mbps";
        }

        UpdateProcessList();
    }

    private readonly List<Panel> _processRows = new();

    private void UpdateProcessList()
    {
        if (_processScroll == null) return;
        var content = _processScroll.Content;

        if (_processRows.Count == 0)
        {
            for (var i = 0; i < 12; i++)
            {
                var row = new Panel { Height = 32, Width = 400, BackColor = Theme.Row, Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
                RoundedPanel.Attach(row, 8, Theme.Row, Theme.Panel);
                row.Controls.Add(new Label
                {
                    Name = "name",
                    Font = Theme.SubFont,
                    ForeColor = Theme.Text,
                    BackColor = Theme.Row,
                    Location = new Point(12, 7),
                    AutoSize = true,
                    MaximumSize = new Size(280, 20),
                });
                row.Controls.Add(new Label
                {
                    Name = "mem",
                    Font = Theme.SmallFont,
                    ForeColor = Theme.Muted,
                    BackColor = Theme.Row,
                    AutoSize = true,
                    Anchor = AnchorStyles.Top | AnchorStyles.Right,
                    Location = new Point(300, 8),
                });
                content.Controls.Add(row);
                _processRows.Add(row);
            }
        }

        if (_resourcesPage?.Visible != true) return;

        var rowW = Math.Max(200, content.Width);
        var procs = _monitor.GetTopProcesses(12);
        var y = 0;
        for (var i = 0; i < _processRows.Count; i++)
        {
            var row = _processRows[i];
            row.Width = rowW;
            if (i < procs.Count)
            {
                row.Visible = true;
                row.Location = new Point(0, y);
                row.Controls["name"]!.Text = procs[i].Name;
                row.Controls["mem"]!.Text = $"{procs[i].MemMb:0.#} MB";
                row.Controls["mem"]!.Location = new Point(row.Width - 88, 8);
                y += 36;
            }
            else row.Visible = false;
        }

        _processScroll.SetContentHeight(Math.Max(y, 1));
        _processScroll.Sync();
    }

    private static RoundedButton MakePrimaryButton(string text) => new()
    {
        Text = text,
        FillColor = Theme.Accent,
        HoverColor = Theme.AccentDim,
        TextColor = Theme.BtnTextOnAccent,
        ShowBorder = false,
        Font = Theme.BoldFont,
        Width = 144,
        Height = 34,
        CornerRadius = 10,
        BackColor = Theme.Bg,
    };

    private static RoundedButton MakeGhostButton(string text) => new()
    {
        Text = text,
        FillColor = Theme.Bg,
        HoverColor = Theme.Row,
        TextColor = Theme.Muted,
        BorderColor = Theme.Stroke,
        ShowBorder = true,
        Font = Theme.SmallFont,
        Width = 88,
        Height = 32,
        CornerRadius = 8,
        BackColor = Theme.Bg,
    };

    private void SaveToggles() =>
        TweakEngine.SaveToggleState(_toggles.ToDictionary(kv => kv.Key, kv => kv.Value.Checked));

    private void SetAllToggles(bool on)
    {
        foreach (var t in _toggles.Values) t.Checked = on;
        SaveToggles();
    }

    private void WriteLog(string line)
    {
        if (InvokeRequired) { BeginInvoke(() => WriteLog(line)); return; }
        EnsureLogPage();
        _logBox!.AppendText(line + Environment.NewLine);
    }

    private void RefreshSystem()
    {
        EnsureSystemPage();
        Task.Run(() =>
        {
            var info = TweakEngine.GetSystemInfo();
            var text =
                $"OS          {info.OsName}\r\n\r\n" +
                $"CPU         {info.Cpu}\r\n\r\n" +
                $"GPU         {info.Gpu}\r\n\r\n" +
                $"RAM         {info.RamGb:0.#} GB\r\n\r\n" +
                $"Power       {info.PowerPlan}\r\n\r\n" +
                $"Game Mode   {Fmt(info.GameMode)}\r\n" +
                $"Game DVR    {Fmt(info.GameDvr)}\r\n" +
                $"HAGS        {Fmt(info.Hags)}\r\n\r\n" +
                $"Elevated    {(info.IsAdmin ? "Yes" : "No")}";
            BeginInvoke(() => _sysBox!.Text = text);
        });
    }

    private static string Fmt(bool? v) => v == true ? "ON" : v == false ? "OFF" : "?";

    private async void OnApply()
    {
        var selected = _toggles.Where(kv => kv.Value.Checked).Select(kv => kv.Key).ToList();
        if (selected.Count == 0)
        {
            MessageBox.Show("Turn on at least one tweak first.", "Precise Optimizer", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        if (MessageBox.Show($"Apply {selected.Count} optimization(s)?\nRegistry backup is saved automatically.",
                "Precise Optimizer", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            return;

        ShowPage("Log");
        _applyBtn.Enabled = false;
        try
        {
            WriteLog("=== Apply started ===");
            var results = await Task.Run(() => TweakEngine.ApplySelected(selected, WriteLog));
            var ok = results.Count(r => r.Ok);
            WriteLog($"=== Done: {ok}/{results.Count} succeeded ===");
            RefreshSystem();
            MessageBox.Show($"Applied {ok}/{results.Count} tweak(s).", "Precise Optimizer", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        finally { _applyBtn.Enabled = true; }
    }

    private async void OnRestore()
    {
        if (MessageBox.Show("Restore backed-up registry values?", "Precise Optimizer", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            return;
        ShowPage("Log");
        _applyBtn.Enabled = false;
        try
        {
            WriteLog("=== Restore started ===");
            var result = await Task.Run(() => TweakEngine.RestoreBackup(WriteLog));
            WriteLog($"{(result.Ok ? "OK" : "FAIL")} — {result.Message}");
            RefreshSystem();
        }
        finally { _applyBtn.Enabled = true; }
    }
}
