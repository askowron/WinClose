using System.Text.Json;

namespace WinClose;

/// <summary>
/// Okno automatyzacji: cykliczne akcje (dni tygodnia + godzina) i wylogowanie po bezczynności.
/// Zapis włącza/wyłącza agenta w tle (zasobnik + autostart).
/// </summary>
internal sealed class AutomationForm : Form
{
    private const int RowW = 372, RowH = 88, RowGap = 8;

    private readonly AutomationSettings _s;
    private readonly Label _summary;
    private readonly Panel _list;
    private readonly Label _empty;
    private readonly ToggleSwitch _idleToggle;
    private readonly SpinnerBox _idleMinutes;
    private readonly SpinnerBox _idleWarning;
    private static Lang T => L.Current;
    private bool _shown;

    public AutomationForm() : this(null) { }

    /// <param name="preset">Ustawienia początkowe zamiast zapisanych (zrzuty do dokumentacji).</param>
    internal AutomationForm(AutomationSettings? preset)
    {
        // kopia robocza – zapis dopiero po „Zapisz”
        var loaded = preset ?? Automation.Load();
        _s = JsonSerializer.Deserialize<AutomationSettings>(JsonSerializer.Serialize(loaded)) ?? new();

        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        SuspendLayout();

        Text = $"WinClose – {T.Automation}";
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(440, 600);
        BackColor = Theme.Bg;
        ForeColor = Theme.Text;
        Font = Theme.TextFont(9.5f);
        Icon = Theme.CreateAppIcon();
        DoubleBuffered = true;

        // ── Nagłówek ──
        var badge = new IconBadge { Glyph = Theme.GlyphRepeat, Location = new Point(24, 22), Size = new Size(46, 46) };
        var title = new Label { Text = T.Automation, Font = Theme.Semibold(15), AutoSize = true, Location = new Point(82, 20) };
        _summary = new Label { Font = Theme.TextFont(9), ForeColor = Theme.SubText, AutoSize = true, Location = new Point(84, 50) };

        // ── Akcje cykliczne ──
        var recTitle = new Label { Text = T.RecurringTitle, Font = Theme.Semibold(10.5f), AutoSize = true, Location = new Point(24, 92) };
        var btnAdd = new ModernButton
        {
            Text = T.Add, Glyph = Theme.GlyphAdd, Kind = ButtonKind.Ghost, Font = Theme.Semibold(9),
            Location = new Point(296, 86), Size = new Size(120, 30),
        };
        btnAdd.Click += (_, _) => AddRow(new RecurringAction(), scroll: true);

        _list = new Panel { Location = new Point(24, 124), Size = new Size(392, 262), AutoScroll = true, BackColor = Theme.Bg };
        _empty = new Label
        {
            Text = T.NoRecurring, ForeColor = Theme.SubText, Font = Theme.TextFont(9),
            TextAlign = ContentAlignment.MiddleCenter, Location = new Point(0, 0), Size = new Size(RowW, 80),
        };
        _list.Controls.Add(_empty);

        // ── Bezczynność ──
        _idleToggle = new ToggleSwitch { Location = new Point(24, 404), Checked = _s.IdleLogoff };
        var idleTitle = new Label { Text = T.IdleTitle, Font = Theme.Semibold(10.5f), AutoSize = true, Location = new Point(72, 402) };

        var idleRow = new FlowLayoutPanel
        {
            Location = new Point(24, 438), Size = new Size(392, 36), WrapContents = false, BackColor = Theme.Bg,
        };
        _idleMinutes = SmallSpinner(1, 99, _s.IdleMinutes);
        _idleWarning = SmallSpinner(10, 99, _s.IdleWarningSeconds);
        idleRow.Controls.AddRange([
            RowLabel(T.IdleAfter), _idleMinutes, RowLabel(T.Min, sub: true, gapAfter: 20),
            RowLabel(T.IdleWarning), _idleWarning, RowLabel(T.Sec, sub: true),
        ]);

        // ── Informacja ──
        var infoIcon = new Label
        {
            Text = Theme.GlyphInfo, Font = Theme.Icon(10), ForeColor = Theme.Accent,
            TextAlign = ContentAlignment.TopCenter, Location = new Point(24, 492), Size = new Size(20, 20),
        };
        var info = new Label
        {
            Text = T.BackgroundNote, Font = Theme.TextFont(8.75f), ForeColor = Theme.SubText,
            Location = new Point(48, 490), Size = new Size(368, 40),
        };

        // ── Przyciski ──
        var btnCancel = new ModernButton { Text = T.Cancel, Kind = ButtonKind.Secondary, Radius = 10, Location = new Point(196, 540), Size = new Size(106, 42) };
        var btnSave = new ModernButton { Text = T.Save, Kind = ButtonKind.Primary, Radius = 10, Font = Theme.Semibold(10), Location = new Point(310, 540), Size = new Size(106, 42) };
        btnCancel.Click += (_, _) => Close();
        btnSave.Click += (_, _) => SaveAndClose();
        AcceptButton = btnSave;
        CancelButton = btnCancel;

        Controls.AddRange([badge, title, _summary, recTitle, btnAdd, _list, _idleToggle, idleTitle, idleRow,
                           infoIcon, info, btnCancel, btnSave]);

        _idleToggle.CheckedChanged += (_, _) => { _s.IdleLogoff = _idleToggle.Checked; UpdateState(); };
        _idleMinutes.ValueChanged += (_, _) => { _s.IdleMinutes = _idleMinutes.Value; UpdateState(); };
        _idleWarning.ValueChanged += (_, _) => _s.IdleWarningSeconds = _idleWarning.Value;

        foreach (var r in _s.Recurring) AddRow(r, scroll: false);
        UpdateState();

        ResumeLayout(false);
        PerformLayout();
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        _shown = true;
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Theme.DarkTitleBar(Handle, Theme.Bg);
        Theme.DarkScrollbars(_list.Handle);
    }

    private static SpinnerBox SmallSpinner(int min, int max, int value) => new()
    {
        Minimum = min, Maximum = max, Value = Math.Clamp(value, min, max), Wrap = false,
        Font = Theme.Semibold(12), Size = new Size(46, 32), Margin = new Padding(0, 2, 6, 0),
    };

    private static Label RowLabel(string text, bool sub = false, int gapAfter = 8) => new()
    {
        Text = text, AutoSize = true, ForeColor = sub ? Theme.SubText : Theme.Text,
        Font = Theme.TextFont(9), Margin = new Padding(0, 9, gapAfter, 0),
    };

    // ── Wiersz akcji cyklicznej ──

    private void AddRow(RecurringAction r, bool scroll)
    {
        if (!_s.Recurring.Contains(r)) _s.Recurring.Add(r);

        var row = new RoundedPanel { Size = new Size(RowW, RowH), FillColor = Theme.Surface, Tag = r };

        var toggle = new ToggleSwitch { Location = new Point(12, 14), Checked = r.Enabled };
        // 4 akcje w 164 px – ikony zamiast tekstu (nazwa w podpowiedzi)
        var actions = Enum.GetValues<PowerAction>();
        var action = new SegmentedControl(actions.Select(a => a.Glyph()).ToArray())
        {
            Location = new Point(60, 8), Size = new Size(164, 34), Font = Theme.Icon(11), SelectedIndex = (int)r.Action,
        };
        var actionTip = new ToolTip();
        actionTip.SetToolTip(action, T.Action(r.Action));
        var hour = new SpinnerBox { Maximum = 23, Value = r.Hour, Font = Theme.Semibold(13), Location = new Point(232, 8), Size = new Size(42, 34) };
        var colon = new Label
        {
            Text = ":", Font = Theme.Semibold(12), ForeColor = Theme.SubText, BackColor = Theme.Surface,
            TextAlign = ContentAlignment.MiddleCenter, Location = new Point(274, 8), Size = new Size(10, 32),
        };
        var minute = new SpinnerBox { Maximum = 59, Value = r.Minute, Font = Theme.Semibold(13), Location = new Point(284, 8), Size = new Size(42, 34) };
        var del = new ModernButton { Glyph = Theme.GlyphDelete, Kind = ButtonKind.Ghost, Location = new Point(334, 10), Size = new Size(28, 30), TabStop = false };
        new ToolTip().SetToolTip(del, T.Remove);

        row.Controls.AddRange([toggle, action, hour, colon, minute, del]);

        // dni tygodnia: od poniedziałku
        // skróty dni: „Mon”, „pon”, „Mo”, „пн”, „周一”, „月” – maks. 3 znaki, bez kropki
        var names = T.Culture.DateTimeFormat.AbbreviatedDayNames
            .Select(n => n.TrimEnd('.') is var t && t.Length > 3 ? t[..3] : t).ToArray();
        for (int i = 0; i < 7; i++)
        {
            int bit = 1 << i;
            var chip = new ChipToggle
            {
                Text = names[(i + 1) % 7], Checked = (r.Days & bit) != 0,
                Location = new Point(12 + i * 37, 50), Size = new Size(34, 28),
            };
            chip.CheckedChanged += (_, _) => { r.Days = chip.Checked ? r.Days | bit : r.Days & ~bit; UpdateState(); };
            row.Controls.Add(chip);
        }

        var warnIcon = new Label
        {
            Text = Theme.GlyphWarning, Font = Theme.Icon(9), ForeColor = Theme.Warning, BackColor = Theme.Surface,
            TextAlign = ContentAlignment.MiddleCenter, Location = new Point(276, 50), Size = new Size(20, 28),
        };
        var warn = new SpinnerBox
        {
            Minimum = 1, Maximum = 60, Value = Math.Clamp(r.WarningMinutes, 1, 60), Wrap = false,
            Font = Theme.Semibold(11), Location = new Point(298, 50), Size = new Size(36, 28),
        };
        var warnUnit = new Label
        {
            Text = T.Min, ForeColor = Theme.SubText, BackColor = Theme.Surface, Font = Theme.TextFont(8.5f),
            TextAlign = ContentAlignment.MiddleLeft, Location = new Point(336, 50), Size = new Size(34, 28),
        };
        var tip = new ToolTip();
        tip.SetToolTip(warnIcon, T.WarnBefore);
        tip.SetToolTip(warn, T.WarnBefore);
        row.Controls.AddRange([warnIcon, warn, warnUnit]);

        toggle.CheckedChanged += (_, _) => { r.Enabled = toggle.Checked; UpdateState(); };
        action.SelectedIndexChanged += (_, _) =>
        {
            r.Action = (PowerAction)action.SelectedIndex;
            actionTip.SetToolTip(action, T.Action(r.Action));
        };
        hour.ValueChanged += (_, _) => r.Hour = hour.Value;
        minute.ValueChanged += (_, _) => r.Minute = minute.Value;
        warn.ValueChanged += (_, _) => r.WarningMinutes = warn.Value;
        del.Click += (_, _) =>
        {
            _s.Recurring.Remove(r);
            _list.Controls.Remove(row);
            row.Dispose();
            LayoutRows();
            UpdateState();
        };

        // wiersze dodane po wyświetleniu okna nie są już skalowane automatycznie (DPI)
        if (_shown && DeviceDpi != 96) row.Scale(new SizeF(DeviceDpi / 96f, DeviceDpi / 96f));

        _list.Controls.Add(row);
        LayoutRows();
        UpdateState();
        if (scroll) _list.ScrollControlIntoView(row);
    }

    private void LayoutRows()
    {
        var rows = _list.Controls.OfType<RoundedPanel>().ToList();
        int y = 0;
        float s = DeviceDpi / 96f;
        foreach (var row in rows)
        {
            row.Location = new Point(0, y + _list.AutoScrollPosition.Y);
            y += row.Height + (int)(RowGap * s);
        }
        _empty.Visible = rows.Count == 0;
    }

    private void UpdateState()
    {
        _summary.Text = T.AutomationSummary(_s);
        _idleMinutes.Enabled = _idleWarning.Enabled = _idleToggle.Checked;
    }

    private void SaveAndClose()
    {
        try
        {
            Automation.Apply(_s);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "WinClose", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }
        DialogResult = DialogResult.OK;
        Close();
    }
}
