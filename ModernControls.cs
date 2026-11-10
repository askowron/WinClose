using System.Drawing.Drawing2D;

namespace WinClose;

/// <summary>Baza dla kontrolek rysowanych ręcznie.</summary>
internal abstract class ModernControl : Control
{
    protected ModernControl()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        ForeColor = Theme.Text;
    }

    /// <summary>Przelicza piksele logiczne (96 DPI) na fizyczne.</summary>
    protected float Px(float v) => v * DeviceDpi / 96f;

    protected Graphics Prepare(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Parent?.BackColor ?? Theme.Bg);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        return g;
    }

    protected static void DrawCentered(Graphics g, string text, Font font, Rectangle r, Color c) =>
        TextRenderer.DrawText(g, text, font, r, c,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
}

// ═════════════════════════════════════════════════════════════
internal enum ButtonKind { Primary, Secondary, Ghost, Danger }

internal sealed class ModernButton : ModernControl, IButtonControl
{
    private bool _hover, _down;

    public ButtonKind Kind { get; set; } = ButtonKind.Secondary;
    public string Glyph { get; set; } = "";
    public float Radius { get; set; } = 8;
    public DialogResult DialogResult { get; set; }

    public ModernButton()
    {
        Cursor = Cursors.Hand;
        Font = Theme.Semibold(9.5f);
        Size = new Size(100, 36);
    }

    public void NotifyDefault(bool value) { }
    public void PerformClick() { if (Enabled) OnClick(EventArgs.Empty); }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = _down = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { _down = true; Invalidate(); base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { _down = false; Invalidate(); base.OnMouseUp(e); }
    protected override void OnEnabledChanged(EventArgs e) { Cursor = Enabled ? Cursors.Hand : Cursors.Default; Invalidate(); base.OnEnabledChanged(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = Prepare(e);

        Color bg, fg, border = Color.Empty;
        switch (Kind)
        {
            case ButtonKind.Primary: bg = Theme.Accent; fg = Color.White; break;
            case ButtonKind.Danger:  bg = Theme.Danger; fg = Color.White; break;
            case ButtonKind.Ghost:   bg = _hover ? Theme.SurfaceHover : Color.Transparent; fg = _hover ? Theme.Text : Theme.SubText; break;
            default:                 bg = _hover ? Theme.SurfaceHover : Theme.Surface; fg = Theme.Text; border = Theme.Border; break;
        }

        if (Kind is ButtonKind.Primary or ButtonKind.Danger)
        {
            if (_down) bg = Theme.Blend(bg, Color.Black, 0.18f);
            else if (_hover) bg = Theme.Blend(bg, Color.White, 0.12f);
        }
        else if (_down) bg = Theme.Blend(Theme.SurfaceHover, Color.White, 0.06f);

        if (!Enabled) { bg = Theme.Surface; fg = Theme.Blend(Theme.SubText, Theme.Surface, 0.4f); border = Color.Empty; }

        var rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
        using (var path = Theme.RoundRect(rect, Px(Radius)))
        {
            if (bg.A > 0) using (var b = new SolidBrush(bg)) g.FillPath(b, path);
            if (!border.IsEmpty) using (var p = new Pen(border)) g.DrawPath(p, path);
        }

        // Tekst + opcjonalna ikona
        const TextFormatFlags f = TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter;
        using var iconFont = Theme.Icon(Font.SizeInPoints);
        int gap = string.IsNullOrEmpty(Glyph) || string.IsNullOrEmpty(Text) ? 0 : (int)Px(8);
        int wIcon = string.IsNullOrEmpty(Glyph) ? 0 : TextRenderer.MeasureText(g, Glyph, iconFont, Size, f).Width;
        int wText = TextRenderer.MeasureText(g, Text, Font, Size, f).Width;
        int x = (Width - (wIcon + gap + wText)) / 2;

        if (wIcon > 0)
            TextRenderer.DrawText(g, Glyph, iconFont, new Rectangle(x, 0, wIcon, Height), fg, f);
        TextRenderer.DrawText(g, Text, Font, new Rectangle(x + wIcon + gap, 0, wText + 2, Height), fg, f);
    }
}

// ═════════════════════════════════════════════════════════════
/// <summary>Przełącznik segmentowy z animowanym wskaźnikiem.</summary>
internal sealed class SegmentedControl : ModernControl
{
    private string[] _items;
    private readonly System.Windows.Forms.Timer _anim = new() { Interval = 12 };
    private int _selected;
    private float _indicator;
    private int _hover = -1;

    public event EventHandler? SelectedIndexChanged;

    public SegmentedControl(string[] items)
    {
        _items = items;
        Cursor = Cursors.Hand;
        Font = Theme.Semibold(9.5f);
        _anim.Tick += (_, _) =>
        {
            _indicator += (_selected - _indicator) * 0.28f;
            if (Math.Abs(_selected - _indicator) < 0.01f) { _indicator = _selected; _anim.Stop(); }
            Invalidate();
        };
    }

    /// <summary>Podmienia etykiety segmentów (ta sama liczba – np. przy zmianie języka).</summary>
    public void SetItems(string[] items) { _items = items; Invalidate(); }

    public int SelectedIndex
    {
        get => _selected;
        set
        {
            value = Math.Clamp(value, 0, _items.Length - 1);
            if (value == _selected) return;
            _selected = value;
            _anim.Start();
            SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    private float Pad => Px(4);
    private float SegW => (Width - 2 * Pad) / _items.Length;
    private int IndexAt(int x) => Math.Clamp((int)((x - Pad) / SegW), 0, _items.Length - 1);

    protected override void OnMouseDown(MouseEventArgs e) { SelectedIndex = IndexAt(e.X); base.OnMouseDown(e); }
    protected override void OnMouseMove(MouseEventArgs e) { int h = IndexAt(e.X); if (h != _hover) { _hover = h; Invalidate(); } base.OnMouseMove(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = -1; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = Prepare(e);
        var outer = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
        using (var path = Theme.RoundRect(outer, Px(10)))
        using (var b = new SolidBrush(Theme.Surface))
        using (var p = new Pen(Theme.Border))
        {
            g.FillPath(b, path);
            g.DrawPath(p, path);
        }

        var ind = new RectangleF(Pad + _indicator * SegW, Pad, SegW, Height - 2 * Pad - 1);
        using (var path = Theme.RoundRect(ind, Px(7)))
        using (var b = new SolidBrush(Theme.Accent))
            g.FillPath(b, path);

        // Za długie etykiety (np. inne języki) → wspólnie zmniejszona czcionka
        float room = SegW - Px(10);
        float widest = _items.Max(t => (float)TextRenderer.MeasureText(g, t, Font, Size.Empty, TextFormatFlags.NoPadding).Width);
        using var shrunk = widest > room ? new Font(Font.FontFamily, Font.Size * room / widest, Font.Style) : null;
        var font = shrunk ?? Font;

        for (int i = 0; i < _items.Length; i++)
        {
            var r = new Rectangle((int)(Pad + i * SegW), 0, (int)SegW, Height);
            float sel = 1 - Math.Min(1, Math.Abs(_indicator - i));
            var baseCol = i == _hover ? Theme.Text : Theme.SubText;
            DrawCentered(g, _items[i], font, r, Theme.Blend(baseCol, Color.White, sel));
        }
    }
}

// ═════════════════════════════════════════════════════════════
/// <summary>Duże pole liczbowe: kółko myszy, strzałki, klikanie góra/dół, wpisywanie cyfr.</summary>
internal sealed class SpinnerBox : ModernControl
{
    private int _value, _min, _max = 23;
    private int _hoverZone;            // -1 dół, 0 środek, 1 góra, 2 poza
    private int _repeatDir;
    private readonly System.Windows.Forms.Timer _repeat = new();
    private string _typed = "";
    private DateTime _lastTyped;

    public bool Wrap { get; set; } = true;
    public event EventHandler? ValueChanged;
    /// <summary>Wywoływane przy przejściu przez granicę zakresu (+1 / -1) – do przenoszenia minut na godziny.</summary>
    public event Action<int>? Wrapped;

    public SpinnerBox()
    {
        SetStyle(ControlStyles.Selectable, true);
        TabStop = true;
        Cursor = Cursors.Hand;
        Font = Theme.Light(40);
        _hoverZone = 2;
        _repeat.Tick += (_, _) => { _repeat.Interval = 55; Step(_repeatDir); };
    }

    public int Minimum { get => _min; set { _min = value; Value = _value; } }
    public int Maximum { get => _max; set { _max = value; Value = _value; } }

    public int Value
    {
        get => _value;
        set
        {
            int v = Math.Clamp(value, _min, _max);
            if (v == _value) return;
            _value = v;
            Invalidate();
            ValueChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>Zmienia wartość o 1. Zwraca false, gdy zablokowane na granicy.</summary>
    public bool Step(int dir)
    {
        int n = _value + dir;
        if (n > _max) { if (!Wrap) return false; Value = _min; Wrapped?.Invoke(1); return true; }
        if (n < _min) { if (!Wrap) return false; Value = _max; Wrapped?.Invoke(-1); return true; }
        Value = n;
        return true;
    }

    private int ZoneAt(int y) => y < Height * 0.3 ? 1 : y > Height * 0.7 ? -1 : 0;

    protected override void OnMouseDown(MouseEventArgs e)
    {
        Focus();
        int dir = ZoneAt(e.Y);
        if (e.Button == MouseButtons.Left && dir != 0)
        {
            Step(dir);
            _repeatDir = dir;
            _repeat.Interval = 400;
            _repeat.Start();
        }
        base.OnMouseDown(e);
    }

    protected override void OnMouseUp(MouseEventArgs e) { _repeat.Stop(); base.OnMouseUp(e); }
    protected override void OnMouseMove(MouseEventArgs e) { int z = ZoneAt(e.Y); if (z != _hoverZone) { _hoverZone = z; Invalidate(); } base.OnMouseMove(e); }
    protected override void OnMouseLeave(EventArgs e) { _hoverZone = 2; _repeat.Stop(); Invalidate(); base.OnMouseLeave(e); }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        Step(e.Delta > 0 ? 1 : -1);
        if (e is HandledMouseEventArgs h) h.Handled = true;
        base.OnMouseWheel(e);
    }

    protected override bool IsInputKey(Keys keyData) => keyData is Keys.Up or Keys.Down || base.IsInputKey(keyData);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Up) { Step(1); e.Handled = true; }
        else if (e.KeyCode == Keys.Down) { Step(-1); e.Handled = true; }
        base.OnKeyDown(e);
    }

    protected override void OnKeyPress(KeyPressEventArgs e)
    {
        if (char.IsDigit(e.KeyChar))
        {
            if ((DateTime.Now - _lastTyped).TotalSeconds > 1.2 || _typed.Length >= 2) _typed = "";
            _typed += e.KeyChar;
            _lastTyped = DateTime.Now;
            Value = int.Parse(_typed);
            e.Handled = true;
        }
        base.OnKeyPress(e);
    }

    protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
    protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = Prepare(e);
        bool hover = _hoverZone != 2;

        var rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
        using (var path = Theme.RoundRect(rect, Math.Min(Px(16), Height / 3f)))
        using (var b = new SolidBrush(hover ? Theme.SurfaceHover : Theme.Surface))
        using (var p = new Pen(Focused ? Theme.Accent : Theme.Border, Focused ? Px(1.5f) : 1f))
        {
            g.FillPath(b, path);
            g.DrawPath(p, path);
        }

        DrawCentered(g, _value.ToString("00"), Font, ClientRectangle, Theme.Text);

        // Strzałki tylko w dużej wersji; kompaktowa (np. w oknie automatyzacji) – kółko/klawisze/klik
        if ((hover || Focused) && Height >= Px(60))
        {
            using var icon = Theme.Icon(9);
            int h = (int)Px(26);
            DrawCentered(g, Theme.GlyphUp, icon, new Rectangle(0, (int)Px(4), Width, h),
                _hoverZone == 1 ? Theme.Accent : Theme.SubText);
            DrawCentered(g, Theme.GlyphDown, icon, new Rectangle(0, Height - h - (int)Px(4), Width, h),
                _hoverZone == -1 ? Theme.Accent : Theme.SubText);
        }
    }
}

// ═════════════════════════════════════════════════════════════
/// <summary>Panel z zaokrąglonym tłem.</summary>
internal sealed class RoundedPanel : Panel
{
    public Color FillColor { get; set; } = Theme.Surface;
    public float Radius { get; set; } = 12;

    public RoundedPanel()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Parent?.BackColor ?? Theme.Bg);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var path = Theme.RoundRect(new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), Radius * DeviceDpi / 96f);
        using var b = new SolidBrush(FillColor);
        g.FillPath(b, path);
    }
}

// ═════════════════════════════════════════════════════════════
/// <summary>Okrągła ikona z półprzezroczystym tłem w kolorze akcentu.</summary>
internal sealed class IconBadge : ModernControl
{
    public string Glyph { get; set; } = Theme.GlyphPower;
    public Color Color { get; set; } = Theme.Accent;

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = Prepare(e);
        using (var b = new SolidBrush(Color.FromArgb(48, Color)))
            g.FillEllipse(b, 0, 0, Width - 1, Height - 1);
        using var f = Theme.Icon(Height * 0.3f * 96f / DeviceDpi);
        DrawCentered(g, Glyph, f, ClientRectangle, Color);
    }
}

// ═════════════════════════════════════════════════════════════
/// <summary>Cienki pasek postępu.</summary>
internal sealed class ProgressLine : ModernControl
{
    private float _value = 1f;
    private Color _color = Theme.Accent;

    public float Value { get => _value; set { _value = Math.Clamp(value, 0f, 1f); Invalidate(); } }
    public Color BarColor { get => _color; set { _color = value; Invalidate(); } }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = Prepare(e);
        float r = Height / 2f;
        using (var path = Theme.RoundRect(new RectangleF(0, 0, Width, Height), r))
        using (var b = new SolidBrush(Theme.Border))
            g.FillPath(b, path);

        float w = Width * _value;
        if (w < 1) return;
        using (var path = Theme.RoundRect(new RectangleF(0, 0, Math.Max(w, Height), Height), r))
        using (var b = new SolidBrush(_color))
            g.FillPath(b, path);
    }
}

// ═════════════════════════════════════════════════════════════
/// <summary>Ciemny renderer menu kontekstowego.</summary>
internal sealed class DarkMenuRenderer : ToolStripProfessionalRenderer
{
    public DarkMenuRenderer() : base(new Colors()) { RoundedEdges = false; }

    protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
    {
        e.TextColor = e.Item.Selected ? Color.White : Theme.Text;
        base.OnRenderItemText(e);
    }

    protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
    {
        var r = e.ImageRectangle;
        using var f = Theme.Icon(9);
        TextRenderer.DrawText(e.Graphics, Theme.GlyphCheck, f, r, Theme.Accent,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }

    private sealed class Colors : ProfessionalColorTable
    {
        public override Color ToolStripDropDownBackground => Theme.Surface;
        public override Color ImageMarginGradientBegin => Theme.Surface;
        public override Color ImageMarginGradientMiddle => Theme.Surface;
        public override Color ImageMarginGradientEnd => Theme.Surface;
        public override Color MenuBorder => Theme.Border;
        public override Color MenuItemBorder => Theme.SurfaceHover;
        public override Color MenuItemSelected => Theme.SurfaceHover;
        public override Color MenuItemSelectedGradientBegin => Theme.SurfaceHover;
        public override Color MenuItemSelectedGradientEnd => Theme.SurfaceHover;
        public override Color SeparatorDark => Theme.Border;
        public override Color SeparatorLight => Theme.Surface;
        public override Color CheckBackground => Theme.Surface;
        public override Color CheckSelectedBackground => Theme.SurfaceHover;
        public override Color CheckPressedBackground => Theme.SurfaceHover;
    }
}

// ═════════════════════════════════════════════════════════════
/// <summary>Przełącznik włącz/wyłącz.</summary>
internal sealed class ToggleSwitch : ModernControl
{
    private bool _checked;
    private float _knob;
    private readonly System.Windows.Forms.Timer _anim = new() { Interval = 12 };

    public event EventHandler? CheckedChanged;

    public ToggleSwitch()
    {
        SetStyle(ControlStyles.Selectable, true);
        TabStop = true;
        Cursor = Cursors.Hand;
        Size = new Size(40, 22);
        _anim.Tick += (_, _) =>
        {
            float target = _checked ? 1 : 0;
            _knob += (target - _knob) * 0.3f;
            if (Math.Abs(target - _knob) < 0.02f) { _knob = target; _anim.Stop(); }
            Invalidate();
        };
    }

    public bool Checked
    {
        get => _checked;
        set
        {
            if (_checked == value) return;
            _checked = value;
            if (IsHandleCreated && Visible) _anim.Start(); else _knob = value ? 1 : 0;
            Invalidate();
            CheckedChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    protected override void OnClick(EventArgs e) { Focus(); Checked = !Checked; base.OnClick(e); }
    protected override bool IsInputKey(Keys keyData) => keyData == Keys.Space || base.IsInputKey(keyData);
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Space) { Checked = !Checked; e.Handled = true; }
        base.OnKeyDown(e);
    }
    protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
    protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = Prepare(e);
        var r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
        var track = Theme.Blend(Theme.Border, Theme.Accent, _knob);
        using (var path = Theme.RoundRect(r, r.Height / 2))
        using (var b = new SolidBrush(track))
        {
            g.FillPath(b, path);
            if (Focused) using (var p = new Pen(Theme.Text, Px(1))) g.DrawPath(p, path);
        }
        float d = Height - Px(6);
        float x = Px(3) + _knob * (Width - d - Px(6));
        using var knob = new SolidBrush(Color.White);
        g.FillEllipse(knob, x, Px(3), d, d);
    }
}

// ═════════════════════════════════════════════════════════════
/// <summary>Przycisk dwustanowy (np. dzień tygodnia).</summary>
internal sealed class ChipToggle : ModernControl
{
    private bool _on, _hover;
    public event EventHandler? CheckedChanged;

    public ChipToggle()
    {
        Cursor = Cursors.Hand;
        Font = Theme.Semibold(8.5f);
    }

    public bool Checked
    {
        get => _on;
        set { if (_on == value) return; _on = value; Invalidate(); CheckedChanged?.Invoke(this, EventArgs.Empty); }
    }

    protected override void OnClick(EventArgs e) { Checked = !Checked; base.OnClick(e); }
    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = Prepare(e);
        var r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
        var bg = _on ? (_hover ? Theme.Blend(Theme.Accent, Color.White, 0.12f) : Theme.Accent)
                     : (_hover ? Theme.SurfaceHover : Theme.Bg);
        using (var path = Theme.RoundRect(r, Px(6)))
        using (var b = new SolidBrush(bg))
        {
            g.FillPath(b, path);
            if (!_on) using (var p = new Pen(Theme.Border)) g.DrawPath(p, path);
        }
        DrawCentered(g, Text, Font, ClientRectangle, _on ? Color.White : Theme.SubText);
    }
}
