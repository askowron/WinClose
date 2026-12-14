namespace WinClose;

/// <summary>
/// Okno ustawień: wybór akcji oraz godziny lub czasu jej wykonania.
/// </summary>
internal sealed class MainForm : Form
{
    private static readonly int[] Presets = [15, 30, 60, 120];

    private readonly SegmentedControl _action;
    private readonly SegmentedControl _mode;
    private readonly IconBadge _badge;
    private readonly Label _title;
    private readonly Label _subtitle;
    private readonly ModernButton _btnLang;
    private readonly ContextMenuStrip _langMenu;
    private readonly SpinnerBox _hours;
    private readonly SpinnerBox _minutes;
    private readonly Label _lblHoursUnit;
    private readonly Label _lblMinutesUnit;
    private readonly List<ModernButton> _chips = [];
    private readonly Label _lblWhen;
    private readonly Label _lblIn;
    private readonly Label _warnIcon;
    private readonly Label _warnText;
    private readonly ModernButton _btnStart;
    private readonly ModernButton _btnAutomation;
    private readonly ModernButton _btnRemote;
    private readonly ToggleSwitch _saverToggle;
    private readonly Label _lblSaver;
    private readonly Label _lblSaverSub;
    private readonly SpinnerBox _saverMinutes;
    private readonly Label _lblSaverUnit;
    private readonly System.Windows.Forms.Timer _clock;
    private CountdownForm? _countdown;
    private ToolTip? _tip;

    private bool AtMode => _mode.SelectedIndex == 0;
    private PowerAction Action => (PowerAction)_action.SelectedIndex;
    private static Lang T => L.Current;

    public MainForm()
    {
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        SuspendLayout();

        Text = "WinClose";
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(380, 716);
        BackColor = Theme.Bg;
        ForeColor = Theme.Text;
        Font = Theme.TextFont(9.5f);
        Icon = Theme.CreateAppIcon();
        DoubleBuffered = true;

        // ── Nagłówek ──
        _badge = new IconBadge { Location = new Point(24, 24), Size = new Size(46, 46) };
        _title = new Label
        {
            Font = Theme.Semibold(15),
            AutoSize = true,
            Location = new Point(82, 22),
        };
        _subtitle = new Label
        {
            Font = Theme.TextFont(9),
            ForeColor = Theme.SubText,
            AutoSize = true,
            Location = new Point(84, 52),
        };

        // ── Język ──
        _btnLang = new ModernButton
        {
            Glyph = Theme.GlyphGlobe,
            Kind = ButtonKind.Ghost,
            Radius = 8,
            Font = Theme.Semibold(8.5f),
            Location = new Point(298, 20),
            Size = new Size(58, 28),
            TabStop = false,
        };
        _langMenu = new ContextMenuStrip
        {
            Renderer = new DarkMenuRenderer(),
            ShowImageMargin = false,
            ShowCheckMargin = true,
            Font = Theme.TextFont(9.5f),
        };
        _btnLang.Click += (_, _) => ShowLanguageMenu();

        // ── Akcja ──
        _action = new SegmentedControl(T.Actions)
        {
            Location = new Point(24, 94),
            Size = new Size(332, 40),
        };

        // ── Tryb ──
        _mode = new SegmentedControl(T.Modes)
        {
            Location = new Point(24, 144),
            Size = new Size(332, 40),
        };

        // ── Pokrętła ──
        _hours = new SpinnerBox { Location = new Point(40, 204), Size = new Size(130, 112), Maximum = 23 };
        var colon = new Label
        {
            Text = ":",
            Font = Theme.Light(36),
            ForeColor = Theme.SubText,
            TextAlign = ContentAlignment.MiddleCenter,
            Location = new Point(170, 204),
            Size = new Size(40, 104),
        };
        _minutes = new SpinnerBox { Location = new Point(210, 204), Size = new Size(130, 112), Maximum = 59 };

        _lblHoursUnit = UnitLabel(new Point(40, 320));
        _lblMinutesUnit = UnitLabel(new Point(210, 320));

        // ── Szybki wybór ──
        for (int i = 0; i < Presets.Length; i++)
        {
            int mins = Presets[i];
            var chip = new ModernButton
            {
                Kind = ButtonKind.Secondary,
                Radius = 16,
                Font = Theme.TextFont(9),
                Location = new Point(24 + i * 85, 352),
                Size = new Size(77, 32),
            };
            chip.Click += (_, _) => SetDelay(mins);
            _chips.Add(chip);
        }

        // ── Karta podsumowania ──
        var card = new RoundedPanel { Location = new Point(24, 400), Size = new Size(332, 62), FillColor = Theme.Surface };
        var clockIcon = new Label
        {
            Text = Theme.GlyphClock,
            Font = Theme.Icon(15),
            ForeColor = Theme.Accent,
            BackColor = Theme.Surface,
            TextAlign = ContentAlignment.MiddleCenter,
            Location = new Point(10, 0),
            Size = new Size(34, 62),
        };
        _lblWhen = new Label
        {
            Font = Theme.Semibold(11.5f),
            BackColor = Theme.Surface,
            AutoSize = true,
            Location = new Point(50, 10),
        };
        _lblIn = new Label
        {
            Font = Theme.TextFont(9),
            ForeColor = Theme.SubText,
            BackColor = Theme.Surface,
            AutoSize = true,
            Location = new Point(51, 34),
        };
        card.Controls.AddRange([clockIcon, _lblWhen, _lblIn]);

        // ── Ostrzeżenie ──
        _warnIcon = new Label
        {
            Text = Theme.GlyphWarning,
            Font = Theme.Icon(10),
            ForeColor = Theme.Warning,
            TextAlign = ContentAlignment.MiddleCenter,
            Location = new Point(24, 472),
            Size = new Size(20, 20),
        };
        _warnText = new Label
        {
            Font = Theme.TextFont(8.75f),
            ForeColor = Theme.SubText,
            AutoSize = true,
            Location = new Point(48, 473),
        };

        // ── Wygaszacz w trakcie odliczania ──
        _saverToggle = new ToggleSwitch { Location = new Point(24, 512), Checked = Settings.RainSaver };
        _lblSaver = new Label
        {
            Font = Theme.Semibold(9.5f), AutoEllipsis = true,
            Location = new Point(72, 502), Size = new Size(214, 20),
        };
        _lblSaverSub = new Label
        {
            Font = Theme.TextFont(8.5f), ForeColor = Theme.SubText, AutoEllipsis = true,
            Location = new Point(72, 522), Size = new Size(214, 20),
        };
        _saverMinutes = new SpinnerBox
        {
            Minimum = 0, Maximum = 99, Value = Settings.RainSaverMinutes, Wrap = false,
            Font = Theme.Semibold(12), Location = new Point(288, 506), Size = new Size(40, 32),
        };
        _lblSaverUnit = new Label
        {
            Font = Theme.TextFont(9), ForeColor = Theme.SubText, AutoSize = true, Location = new Point(331, 514),
        };
        _saverToggle.CheckedChanged += (_, _) => Settings.RainSaver = _saverToggle.Checked;
        _saverMinutes.ValueChanged += (_, _) => Settings.RainSaverMinutes = _saverMinutes.Value;

        // ── Start ──
        _btnStart = new ModernButton
        {
            Kind = ButtonKind.Primary,
            Radius = 10,
            Font = Theme.Semibold(10.5f),
            Location = new Point(24, 552),
            Size = new Size(332, 46),
        };
        _btnStart.Click += (_, _) => StartCountdown();

        // ── Zdalne sterowanie ──
        _btnRemote = new ModernButton
        {
            Glyph = Theme.GlyphPhone,
            Kind = ButtonKind.Ghost,
            Radius = 8,
            Font = Theme.TextFont(9),
            Location = new Point(24, 608),
            Size = new Size(332, 32),
        };
        _btnRemote.Click += (_, _) => ShowRemote();

        // ── Automatyzacja ──
        _btnAutomation = new ModernButton
        {
            Glyph = Theme.GlyphRepeat,
            Kind = ButtonKind.Ghost,
            Radius = 8,
            Font = Theme.TextFont(9),
            Location = new Point(24, 646),
            Size = new Size(332, 32),
        };
        _btnAutomation.Click += (_, _) => ShowAutomation();
        AcceptButton = _btnStart;

        // ── Wersja ──
        var lblVersion = new Label
        {
            Text = $"WinClose {AppVersion}",
            Font = Theme.TextFont(8),
            ForeColor = Theme.Blend(Theme.SubText, Theme.Bg, 0.35f),
            TextAlign = ContentAlignment.MiddleCenter,
            Location = new Point(24, 690),
            Size = new Size(332, 18),
        };

        Controls.AddRange([_btnLang, _badge, _title, _subtitle, _action, _mode, _hours, colon, _minutes,
                           _lblHoursUnit, _lblMinutesUnit, card, _warnIcon, _warnText,
                           _saverToggle, _lblSaver, _lblSaverSub, _saverMinutes, _lblSaverUnit, _btnStart, _btnRemote, _btnAutomation, lblVersion]);
        Controls.AddRange(_chips.ToArray<Control>());

        // ── Logika ──
        _minutes.Wrapped += dir =>
        {
            // 59 → 00 przenosi godzinę; gdy godzin nie da się zmienić, zostań na granicy
            if (!_hours.Step(dir)) _minutes.Value = dir > 0 ? _minutes.Maximum : _minutes.Minimum;
        };
        _hours.ValueChanged += (_, _) => UpdateSummary();
        _minutes.ValueChanged += (_, _) => UpdateSummary();
        _mode.SelectedIndexChanged += (_, _) => ApplyMode();
        _action.SelectedIndexChanged += (_, _) => ApplyAction();

        _clock = new System.Windows.Forms.Timer { Interval = 1000 };
        _clock.Tick += (_, _) => UpdateSummary();
        _clock.Start();

        ApplyTexts();
        ApplyMode();
        ResumeLayout(false);
        PerformLayout();
    }

    private static Label UnitLabel(Point location) => new()
    {
        Font = Theme.TextFont(8.5f),
        ForeColor = Theme.SubText,
        TextAlign = ContentAlignment.MiddleCenter,
        Location = location,
        Size = new Size(130, 20),
    };

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Theme.DarkTitleBar(Handle, Theme.Bg);
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == Keys.F1) { ShowHelpFile(); return true; }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    /// <summary>F1 – otwiera WinClose.chm leżący obok exe.</summary>
    private void ShowHelpFile()
    {
        string chm = Path.Combine(AppContext.BaseDirectory, "WinClose.chm");
        if (File.Exists(chm)) Help.ShowHelp(this, chm);
        else System.Media.SystemSounds.Beep.Play();
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        _hours.Focus();
    }

    // ── Język ───────────────────────────────────────────────

    /// <summary>Rozwija listę języków pod przyciskiem 🌐.</summary>
    internal ToolStripDropDown ShowLanguageMenu()
    {
        BuildLanguageMenu();
        _langMenu.Show(_btnLang, new Point(_btnLang.Width, _btnLang.Height + 2), ToolStripDropDownDirection.BelowLeft);
        return _langMenu;
    }

    private void BuildLanguageMenu()
    {
        _langMenu.Items.Clear();

        var sys = new ToolStripMenuItem($"{T.SystemLanguage} ({L.System.Name})") { Checked = !L.IsOverridden };
        sys.Click += (_, _) => ChangeLanguage(null);
        _langMenu.Items.Add(sys);
        _langMenu.Items.Add(new ToolStripSeparator());

        foreach (var lang in L.All)
        {
            var item = new ToolStripMenuItem(lang.Name) { Checked = L.IsOverridden && lang == L.Current };
            item.Click += (_, _) => ChangeLanguage(lang.Code);
            _langMenu.Items.Add(item);
        }
    }

    private void ChangeLanguage(string? code)
    {
        L.Use(code);
        Settings.Language = code;
        ApplyTexts();
        Automation.SignalReload(); // agent w tle też zmieni język
    }

    /// <summary>Ustawia wszystkie teksty wg bieżącego języka (bez zmiany wartości pól).</summary>
    private void ApplyTexts()
    {
        SuspendLayout();
        _btnLang.Text = T.Code[..2].ToUpperInvariant();
        _btnLang.Invalidate();
        _subtitle.Text = T.Subtitle;
        _action.SetItems(T.Actions);
        _mode.SetItems(T.Modes);
        _lblSaver.Text = T.Saver;
        _lblSaverSub.Text = T.SaverSub;
        _lblSaverUnit.Text = T.Min;
        var tip = _tip ??= new ToolTip();
        tip.SetToolTip(_lblSaver, $"{T.Saver} – {T.SaverSub}");
        tip.SetToolTip(_lblSaverSub, $"{T.Saver} – {T.SaverSub}");
        tip.SetToolTip(_saverMinutes, T.SaverMinutesTip);
        for (int i = 0; i < _chips.Count; i++)
        {
            int m = Presets[i];
            _chips[i].Text = m % 60 == 0 ? T.Hours(m / 60) : T.Minutes(m);
            _chips[i].Invalidate();
        }
        ApplyAction();
        ApplyUnits();
        UpdateSummary();
        UpdateAutomationButton();
        _btnRemote.Text = T.Remote;
        _btnRemote.Invalidate();
        ResumeLayout(true);
    }

    // ── Automatyzacja ───────────────────────────────────────

    private void ShowAutomation()
    {
        using var f = new AutomationForm();
        f.ShowDialog(this);
        UpdateAutomationButton();
    }

    private void ShowRemote()
    {
        using var f = new RemoteForm();
        f.ShowDialog(this);
    }

    private void UpdateAutomationButton()
    {
        _btnAutomation.Text = T.AutomationSummary(Automation.Load());
        _btnAutomation.Invalidate();
    }

    /// <summary>Wersja z assembly (1.0.N – numer poprawki nadaje GitHub Actions).</summary>
    private static string AppVersion =>
        typeof(MainForm).Assembly.GetName().Version is Version v ? $"{v.Major}.{v.Minor}.{v.Build}" : "?";

    // ── Logika ──────────────────────────────────────────────

    private void ApplyAction()
    {
        var a = Action;
        _title.Text = T.Title(a);
        _badge.Glyph = a.Glyph();
        _badge.Invalidate();
        _btnStart.Text = T.ScheduleText(a);
        _btnStart.Glyph = a.Glyph();
        _btnStart.Invalidate();
        // Uśpienie nie zamyka aplikacji – zamiast ostrzeżenia informacja
        bool sleep = a == PowerAction.Sleep;
        _warnIcon.Text = sleep ? Theme.GlyphInfo : Theme.GlyphWarning;
        _warnIcon.ForeColor = sleep ? Theme.Accent : Theme.Warning;
        _warnText.Text = sleep ? T.SleepNote : T.Warning;
    }

    private void ApplyUnits()
    {
        _lblHoursUnit.Text = AtMode ? T.UnitHour : T.UnitHours;
        _lblMinutesUnit.Text = AtMode ? T.UnitMinute : T.UnitMinutes;
    }

    private void ApplyMode()
    {
        if (AtMode)
        {
            _hours.Wrap = true;
            _hours.Maximum = 23;
            // domyślnie: za godzinę, zaokrąglone w górę do 5 minut
            var now = DateTime.Now;
            var t = now.AddMinutes(60 + (5 - now.Minute % 5) % 5);
            _hours.Value = t.Hour;
            _minutes.Value = t.Minute;
        }
        else
        {
            _hours.Wrap = false;
            _hours.Maximum = 99;
            _hours.Value = 1;
            _minutes.Value = 0;
        }
        ApplyUnits();
        UpdateSummary();
    }

    private void SetDelay(int minutes)
    {
        if (AtMode)
        {
            var t = DateTime.Now.AddMinutes(minutes);
            _hours.Value = t.Hour;
            _minutes.Value = t.Minute;
        }
        else
        {
            _hours.Value = minutes / 60;
            _minutes.Value = minutes % 60;
        }
    }

    private DateTime? ComputeTarget()
    {
        var now = DateTime.Now;
        if (AtMode)
        {
            var t = now.Date.AddHours(_hours.Value).AddMinutes(_minutes.Value);
            return t <= now ? t.AddDays(1) : t;
        }
        int total = _hours.Value * 60 + _minutes.Value;
        return total > 0 ? now.AddMinutes(total) : null;
    }

    private void UpdateSummary()
    {
        var target = ComputeTarget();
        if (target is null)
        {
            _lblWhen.Text = T.SetTime;
            _lblIn.Text = T.TimeMustBePositive;
            _btnStart.Enabled = false;
            return;
        }

        var t = target.Value;
        _lblWhen.Text = $"{T.DayName(t)}, {t:HH:mm}";
        _lblIn.Text = T.In(t - DateTime.Now);
        _btnStart.Enabled = true;
    }

    private void StartCountdown()
    {
        if (ComputeTarget() is not DateTime target) return;

        int seconds = (int)Math.Ceiling((target - DateTime.Now).TotalSeconds);
        try
        {
            ShutdownService.Schedule(Action, seconds);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, T.ErrorTitle, MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        ShowCountdown(Action, DateTime.Now.AddSeconds(seconds));
    }

    /// <summary>Pokazuje okno odliczania (akcja musi być już zaplanowana) i chowa okno ustawień.</summary>
    public void ShowCountdown(PowerAction action, DateTime target)
    {
        _action.SelectedIndex = (int)action;
        _countdown = new CountdownForm(action, target);
        _countdown.Cancelled += (_, _) =>
        {
            _countdown = null;
            ApplyMode();
            Show();
            Activate();
        };
        _countdown.Show();
        Hide();
    }

    /// <summary>Wypełnia okno wartościami z wiersza poleceń (gdy nie podano kompletu parametrów).</summary>
    public void Prefill(CliOptions o)
    {
        if (o.Action is PowerAction a) _action.SelectedIndex = (int)a;

        if (o.At is TimeOnly t)
        {
            _mode.SelectedIndex = 0;
            _hours.Value = t.Hour;
            _minutes.Value = t.Minute;
        }
        else if (o.In is TimeSpan d)
        {
            _mode.SelectedIndex = 1;
            int total = (int)Math.Min(99 * 60 + 59, Math.Ceiling(d.TotalMinutes));
            _hours.Value = total / 60;
            _minutes.Value = total % 60;
        }
    }
}
