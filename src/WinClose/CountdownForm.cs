namespace WinClose;

/// <summary>
/// Małe okno zawsze na wierzchu w prawym dolnym rogu ekranu, pokazujące czas do zamknięcia.
/// </summary>
internal sealed class CountdownForm : Form
{
    private readonly PowerAction _action;
    private readonly string _statusConfirm;
    private readonly DateTime _target;
    private readonly DateTime _start = DateTime.Now;
    private readonly Label _icon;
    private readonly Label _lblTime;
    private readonly Label _lblStatus;
    private readonly ProgressLine _progress;
    private readonly ModernButton _btnCancel;
    private readonly ModernButton _btnYes;
    private readonly ModernButton _btnNo;
    private readonly ModernButton _btnSaver;
    private readonly string _header;
    /// <summary>Minuty bezczynności do startu wygaszacza: -1 = wyłączony, 0 = od razu po rozpoczęciu odliczania.</summary>
    private readonly int _saverIdleMinutes = Settings.RainSaver ? Settings.RainSaverMinutes : -1;
    private DigitalRain? _rain;
    private readonly System.Windows.Forms.Timer _timer;
    private readonly System.Windows.Forms.Timer _fade;
    private bool _fallbackFired;
    private bool _allowClose;
    private bool _urgent;
    private int _restTop;

    public event EventHandler? Cancelled;

    /// <summary>Podgląd (zrzuty do dokumentacji): nigdy nie wywołuje shutdown.exe.</summary>
    internal bool Preview { get; init; }

    /// <summary>Anuluj automatycznie przy dowolnej aktywności myszy/klawiatury (wylogowanie po bezczynności).</summary>
    internal bool CancelOnInput { get; init; }
    private readonly uint _inputAtStart = Automation.LastInputTick();

    private string _statusNormal;
    /// <summary>Tekst stanu pod paskiem postępu (domyślnie „Aplikacje zostaną zamknięte” / przy uśpieniu „pozostaną otwarte”).</summary>
    internal string Status
    {
        get => _statusNormal;
        init { _statusNormal = value; _lblStatus!.Text = value; }
    }

    public CountdownForm(PowerAction action, DateTime target)
    {
        _action = action;
        _statusNormal = action == PowerAction.Sleep ? L.Current.SleepStatus : L.Current.StatusNormal;
        _statusConfirm = L.Current.ConfirmText(action);
        _target = target;

        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        SuspendLayout();

        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        TopMost = true;
        ClientSize = new Size(300, 150);
        BackColor = Theme.Surface;
        ForeColor = Theme.Text;
        Font = Theme.TextFont(9);
        DoubleBuffered = true;
        Opacity = 0;

        _icon = new Label
        {
            Text = action.Glyph(),
            Font = Theme.Icon(11),
            ForeColor = Theme.Accent,
            TextAlign = ContentAlignment.MiddleCenter,
            Location = new Point(14, 14),
            Size = new Size(22, 20),
        };
        _header = $"{L.Current.CountdownText(action)}  ·  {L.Current.DayName(target)}, {target:HH:mm}";
        var lblHeader = new Label
        {
            Text = _header,
            ForeColor = Theme.SubText,
            AutoSize = false,
            TextAlign = ContentAlignment.MiddleLeft,
            Location = new Point(40, 14),
            Size = new Size(214, 20),
        };
        _lblTime = new Label
        {
            Font = Theme.Light(28),
            TextAlign = ContentAlignment.MiddleLeft,
            Location = new Point(10, 36),
            Size = new Size(280, 50),
        };
        _progress = new ProgressLine { Location = new Point(16, 92), Size = new Size(268, 4) };
        _lblStatus = new Label
        {
            Text = _statusNormal,
            Font = Theme.TextFont(8.5f),
            ForeColor = Theme.SubText,
            TextAlign = ContentAlignment.MiddleLeft,
            Location = new Point(16, 106),
            Size = new Size(180, 30),
        };

        _btnCancel = new ModernButton { Text = L.Current.Cancel, Kind = ButtonKind.Secondary, Font = Theme.Semibold(9), Location = new Point(204, 106), Size = new Size(80, 30) };
        _btnNo = new ModernButton { Text = L.Current.No, Kind = ButtonKind.Secondary, Font = Theme.Semibold(9), Location = new Point(164, 106), Size = new Size(56, 30), Visible = false };
        _btnYes = new ModernButton { Text = L.Current.Yes, Kind = ButtonKind.Danger, Font = Theme.Semibold(9), Location = new Point(228, 106), Size = new Size(56, 30), Visible = false };

        // wygaszacz „cyfrowy deszcz” na żądanie
        _btnSaver = new ModernButton
        {
            Glyph = Theme.GlyphScreen, Kind = ButtonKind.Ghost, Radius = 6, Font = Theme.TextFont(9),
            Location = new Point(258, 10), Size = new Size(30, 26), TabStop = false,
        };
        _btnSaver.Click += (_, _) => ShowSaver();
        new ToolTip().SetToolTip(_btnSaver, L.Current.Saver);

        _btnCancel.Click += (_, _) => SetConfirm(true);
        _btnNo.Click += (_, _) => SetConfirm(false);
        _btnYes.Click += (_, _) => CancelShutdown();

        // przyciski dodane jako pierwsze = na wierzchu
        Controls.AddRange([_btnSaver, _btnCancel, _btnNo, _btnYes, _icon, lblHeader, _lblTime, _progress, _lblStatus]);

        foreach (Control c in new Control[] { this, _icon, lblHeader, _lblTime, _lblStatus })
            c.MouseDown += DragWindow;

        _timer = new System.Windows.Forms.Timer { Interval = 250 };
        _timer.Tick += (_, _) => UpdateDisplay();

        _fade = new System.Windows.Forms.Timer { Interval = 12 };
        _fade.Tick += (_, _) =>
        {
            Opacity = Math.Min(1, Opacity + 0.07);
            Top += (int)Math.Ceiling((_restTop - Top) * 0.25);
            if (Opacity >= 1 && Top <= _restTop) { Top = _restTop; _fade.Stop(); }
        };

        ResumeLayout(false);
        UpdateDisplay();
    }

    protected override CreateParams CreateParams
    {
        get
        {
            const int WS_EX_TOOLWINDOW = 0x80; // brak w Alt+Tab
            var cp = base.CreateParams;
            cp.ExStyle |= WS_EX_TOOLWINDOW;
            return cp;
        }
    }

    protected override bool ShowWithoutActivation => true;

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Theme.RoundCorners(Handle);
        Theme.BorderColor(Handle, Theme.Border);
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        PlaceInCorner();
        Top = _restTop + (int)(20 * DeviceDpi / 96f); // start nieco niżej – wjazd od dołu
        Microsoft.Win32.SystemEvents.DisplaySettingsChanged += OnDisplayChanged;
        _timer.Start();
        _fade.Start();
        if (_saverIdleMinutes == 0 && !Preview) BeginInvoke(() => ShowSaver());
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        // Na Windows 10 DWM nie rysuje ramki okna bez obramowania – dorysuj ją sami.
        if (!Theme.IsWin11)
        {
            using var pen = new Pen(_urgent ? Theme.Danger : Theme.Border);
            e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
        }
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        // Alt+F4 nie zamyka okna – tylko „Anuluj” (lub zamknięcie systemu).
        if (!_allowClose && e.CloseReason == CloseReason.UserClosing)
        {
            e.Cancel = true;
            return;
        }
        Microsoft.Win32.SystemEvents.DisplaySettingsChanged -= OnDisplayChanged;
        _rain?.Close();
        _timer.Stop();
        _fade.Stop();
        base.OnFormClosing(e);
    }

    private void OnDisplayChanged(object? sender, EventArgs e) => BeginInvoke(() => { PlaceInCorner(); Top = _restTop; });

    private void PlaceInCorner()
    {
        var area = Screen.PrimaryScreen!.WorkingArea; // bez paska zadań
        int margin = (int)(14 * DeviceDpi / 96f);
        Left = area.Right - Width - margin;
        _restTop = area.Bottom - Height - margin;
    }

    private void UpdateDisplay()
    {
        var now = DateTime.Now;
        var left = _target - now;
        if (left < TimeSpan.Zero) left = TimeSpan.Zero;

        _lblTime.Text = left.TotalHours >= 24
            ? $"{(int)left.TotalDays}d {left:hh\\:mm\\:ss}"
            : $"{(int)left.TotalHours:00}:{left:mm\\:ss}";

        double total = (_target - _start).TotalSeconds;
        _progress.Value = total > 0 ? (float)(left.TotalSeconds / total) : 0f;

        bool urgent = left.TotalSeconds <= 60;
        if (urgent != _urgent)
        {
            _urgent = urgent;
            var c = urgent ? Theme.Danger : Theme.Accent;
            _lblTime.ForeColor = urgent ? Theme.Danger : Theme.Text;
            _icon.ForeColor = c;
            _progress.BarColor = c;
            if (IsHandleCreated) Theme.BorderColor(Handle, urgent ? Theme.Danger : Theme.Border);
            Invalidate();
        }

        // Bezczynność: użytkownik wrócił → przerwij bez pytania
        if (CancelOnInput && Automation.LastInputTick() != _inputAtStart)
        {
            CancelShutdown();
            return;
        }

        // Wygaszacz po zadanym czasie bezczynności (przy „0” – ponownie po minucie od zamknięcia go ruchem myszy / klawiszem)
        if (_saverIdleMinutes >= 0 && _rain is null && !Preview && Automation.IdleTime().TotalMinutes >= Math.Max(1, _saverIdleMinutes))
            ShowSaver();

        // Utrzymuj na wierzchu (inne okna TopMost mogą je przykryć) – ale nie nad wygaszaczem
        if (now.Second % 5 == 0 && !_fade.Enabled && _rain is null) { TopMost = false; TopMost = true; }

        // Wylogowanie / uśpienie: Windows ich nie planuje – wykonaj je sami w chwili upływu czasu.
        // Wyłączenie / restart: zabezpieczenie – 15 s po czasie system nadal działa → wymuś ponownie.
        var fireAt = _action.ScheduledBySystem() ? _target.AddSeconds(15) : _target;
        if (!Preview && !_fallbackFired && now >= fireAt)
        {
            _fallbackFired = true;
            // Po uśpieniu aplikacja działa dalej – zamknij odliczanie przed zaśnięciem,
            // by po wybudzeniu wrócić do okna ustawień (lub samego zasobnika).
            if (_action == PowerAction.Sleep) Finish();
            ShutdownService.ExecuteNow(_action);
        }
    }

    /// <summary>Pełnoekranowy wygaszacz z pozostałym czasem; zamyka go dowolna aktywność.</summary>
    internal void ShowSaver(Action? onClosed = null)
    {
        if (_rain is not null) return;
        SetConfirm(false);
        _rain = DigitalRain.Start(() => new RainStatus(_header, _lblTime.Text, _urgent));
        _rain.Closed += (_, _) =>
        {
            _rain = null;
            if (!IsDisposed) { TopMost = false; TopMost = true; }
            onClosed?.Invoke();
        };
    }

    internal void ShowConfirm() => SetConfirm(true);

    internal void ForceClose()
    {
        _allowClose = true;
        Close();
    }

    private void SetConfirm(bool on)
    {
        _btnCancel.Visible = !on;
        _btnNo.Visible = _btnYes.Visible = on;
        _lblStatus.Text = on ? _statusConfirm : _statusNormal;
        _lblStatus.ForeColor = on ? Theme.Text : Theme.SubText;
        // dłuższe teksty (inne języki) zawijają się zamiast wchodzić pod przyciski
        var firstBtn = on ? _btnNo : _btnCancel;
        _lblStatus.Width = firstBtn.Left - _lblStatus.Left - (int)(6 * DeviceDpi / 96f);
    }

    private void CancelShutdown()
    {
        // Wylogowanie / uśpienie nie są planowane w Windows – nie anuluj cudzego zaplanowanego wyłączenia.
        if (_action.ScheduledBySystem() && !Preview) ShutdownService.Abort();
        Finish();
    }

    /// <summary>Zamyka okno odliczania i przywraca okno ustawień (zdarzenie <see cref="Cancelled"/>).</summary>
    private void Finish()
    {
        _allowClose = true;
        Cancelled?.Invoke(this, EventArgs.Empty);
        Close();
    }

    #region Przeciąganie
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool ReleaseCapture();
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

    private void DragWindow(object? sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left) return;
        ReleaseCapture();
        SendMessage(Handle, 0xA1 /*WM_NCLBUTTONDOWN*/, 2 /*HTCAPTION*/, IntPtr.Zero);
        _restTop = Top; // zapamiętaj nową pozycję
    }
    #endregion
}
