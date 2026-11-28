using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace WinClose;

/// <summary>Co wygaszacz pokazuje na środku ekranu.</summary>
internal sealed record RainStatus(string Header, string Time, bool Urgent);

/// <summary>
/// Wygaszacz „cyfrowy deszcz” na czas odliczania: pełny ekran na każdym monitorze, spadające znaki
/// i pozostały czas na środku. Zamyka go tylko przycisk ✕ w ramce lub Esc (odliczanie trwa dalej);
/// ruch myszy jedynie pokazuje kursor.
/// </summary>
internal sealed class DigitalRain
{
    private readonly List<DigitalRainForm> _forms = [];
    private readonly System.Windows.Forms.Timer _watch = new() { Interval = 200 };
    private DateTime _movedAt;
    private bool _cursorHidden;
    private bool _closed;

    public event EventHandler? Closed;

    private DigitalRain(Func<RainStatus> status)
    {
        foreach (var screen in Screen.AllScreens)
        {
            var f = new DigitalRainForm(screen, status);
            f.CloseRequested += (_, _) => Close();
            f.MouseActivity += (_, _) => ShowCursor();
            _forms.Add(f);
        }
        _watch.Tick += (_, _) => HideIdleCursor();
    }

    public static DigitalRain Start(Func<RainStatus> status)
    {
        var rain = new DigitalRain(status);
        foreach (var f in rain._forms) f.Show();
        rain._forms.FirstOrDefault(f => f.IsPrimary)?.Activate(); // klawisze trafiają do wygaszacza
        rain.HideCursor();
        rain._watch.Start();
        return rain;
    }

    // Kursor: ukryty, pokazuje się po ruchu myszy (by kliknąć ✕) i znika po chwili bez ruchu.
    private void ShowCursor()
    {
        _movedAt = DateTime.Now;
        if (!_cursorHidden) return;
        Cursor.Show();
        _cursorHidden = false;
    }

    private void HideCursor()
    {
        if (_cursorHidden) return;
        Cursor.Hide();
        _cursorHidden = true;
    }

    private void HideIdleCursor()
    {
        if (!_cursorHidden && (DateTime.Now - _movedAt).TotalSeconds >= 3 && !_forms.Any(f => f.CloseHovered))
            HideCursor();
    }

    public void Close()
    {
        if (_closed) return;
        _closed = true;
        _watch.Stop();
        _watch.Dispose();
        if (_cursorHidden) Cursor.Show();
        foreach (var f in _forms) f.Close();
        Closed?.Invoke(this, EventArgs.Empty);
    }
}

/// <summary>Jedno okno wygaszacza (jeden monitor).</summary>
internal sealed class DigitalRainForm : Form
{
    // Katakana półszerokości (część lustrzanie odbita), cyfry i kilka symboli
    private const string Charset = "ｦｱｳｴｵｶｷｹｺｻｼｽｾｿﾀﾂﾃﾅﾆﾇﾈﾊﾋﾎﾏﾐﾑﾒﾓﾔﾕﾗﾘﾜ0123456789Z:.\"=*+-<>¦|";
    private static readonly Color Head = Color.FromArgb(225, 255, 230);
    private static readonly Color Glow = Color.FromArgb(60, 255, 110);
    // trzy „głębokości”: bliskie jasne, średnie, dalekie ciemne
    private static readonly Color[] Trails = [Color.FromArgb(70, 255, 110), Color.FromArgb(30, 190, 70), Color.FromArgb(15, 110, 40)];
    private static readonly Color TimeColor = Color.FromArgb(140, 255, 160);
    private static readonly Color UrgentColor = Color.FromArgb(255, 95, 95);
    private const int StreamsPerColumn = 2;

    private readonly Func<RainStatus> _status;
    private readonly System.Windows.Forms.Timer _frame = new() { Interval = 40 };
    private readonly Random _rnd = new();
    private Bitmap? _canvas;
    private Graphics? _cg;
    private Bitmap[] _headGlyphs = [];
    private Bitmap[][] _trailGlyphs = [];
    private int _cell, _rows, _cols, _pad;
    private float[] _y = [], _speed = [];
    private int[] _lastRow = [], _depth = [];
    private Point _mouseAt = Point.Empty;
    private Font? _fTime, _fHead, _fHint, _fIcon;
    /// <summary>Przycisk ✕ w prawym górnym rogu ramki (wyliczany przy rysowaniu).</summary>
    private Rectangle _closeRect;
    private bool _closeHover;
    /// <summary>Szerokość miejsca na czas – tylko rośnie, więc ramka nie zmienia rozmiaru w trakcie odliczania.</summary>
    private int _timeW;
    private readonly SolidBrush _fade = new(Color.FromArgb(13, 0, 0, 0));

    /// <summary>Kliknięto ✕ lub naciśnięto Esc.</summary>
    public event EventHandler? CloseRequested;
    /// <summary>Mysz się poruszyła (pokaż kursor).</summary>
    public event EventHandler? MouseActivity;
    public bool CloseHovered => _closeHover;
    public bool IsPrimary { get; }

    public DigitalRainForm(Screen screen, Func<RainStatus> status)
    {
        _status = status;
        IsPrimary = screen.Primary;
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        Bounds = screen.Bounds;
        ShowInTaskbar = false;
        TopMost = true;
        BackColor = Color.Black;
        KeyPreview = true;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.Opaque, true);
        _frame.Tick += (_, _) => Step();
    }

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= 0x80; // WS_EX_TOOLWINDOW – brak w Alt+Tab
            return cp;
        }
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        Bounds = Screen.FromHandle(Handle).Bounds; // po skalowaniu DPI
        Setup();
        for (int i = 0; i < 90; i++) Step(paint: false); // od razu pełny ekran
        Invalidate();
        _frame.Start();
    }

    private void Setup()
    {
        float scale = DeviceDpi / 96f;
        _cell = Math.Max(14, (int)(22 * scale));
        _pad = _cell / 2;
        _cols = ClientSize.Width / _cell + 1;
        _rows = ClientSize.Height / _cell + 1;

        _canvas = new Bitmap(ClientSize.Width, ClientSize.Height, PixelFormat.Format32bppPArgb);
        _cg = Graphics.FromImage(_canvas);
        _cg.Clear(Color.Black);
        _cg.CompositingQuality = CompositingQuality.HighSpeed;
        _cg.InterpolationMode = InterpolationMode.NearestNeighbor;

        using var font = new Font(PickFont(), _cell * 0.86f, FontStyle.Bold, GraphicsUnit.Pixel);
        static bool Mirror(int i, char c) => i % 3 == 0 && c > 0xFF00;
        _headGlyphs = Charset.Select((c, i) => HeadGlyph(c, font, Mirror(i, c))).ToArray();
        _trailGlyphs = Trails.Select(color => Charset.Select((c, i) => Glyph(c, font, color, Mirror(i, c))).ToArray()).ToArray();

        int n = _cols * StreamsPerColumn;
        _y = new float[n];
        _speed = new float[n];
        _lastRow = new int[n];
        _depth = new int[n];
        for (int i = 0; i < n; i++) Reset(i, initial: true);
    }

    private static string PickFont()
    {
        foreach (var name in new[] { "MS Gothic", "Yu Gothic", "Consolas" })
            using (var f = new Font(name, 10))
                if (f.Name == name) return name;
        return FontFamily.GenericMonospace.Name;
    }

    private static readonly StringFormat Centered = new(StringFormat.GenericTypographic)
    {
        Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center,
    };

    /// <summary>Znak śladu na nieprzezroczystym czarnym polu (zastępuje poprzedni znak w komórce).</summary>
    private Bitmap Glyph(char c, Font font, Color color, bool mirror)
    {
        var bmp = new Bitmap(_cell, _cell, PixelFormat.Format32bppPArgb);
        using (var g = Graphics.FromImage(bmp))
        {
            g.Clear(Color.Black);
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
            using var b = new SolidBrush(color);
            g.DrawString(c.ToString(), font, b, new RectangleF(0, 0, _cell, _cell), Centered);
        }
        if (mirror) bmp.RotateFlip(RotateFlipType.RotateNoneFlipX);
        return bmp;
    }

    /// <summary>Jasna „głowa” strumienia z rozmytą poświatą (przezroczyste tło, większa od komórki).</summary>
    private Bitmap HeadGlyph(char c, Font font, bool mirror)
    {
        int size = _cell + _pad * 2;
        var bmp = new Bitmap(size, size, PixelFormat.Format32bppPArgb);
        using (var g = Graphics.FromImage(bmp))
        {
            g.Clear(Color.Transparent);
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;

            // poświata: znak narysowany w małej skali i powiększony = rozmycie
            int small = Math.Max(4, size / 5);
            using (var tiny = new Bitmap(small, small, PixelFormat.Format32bppPArgb))
            {
                using (var tg = Graphics.FromImage(tiny))
                {
                    tg.Clear(Color.Transparent);
                    tg.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
                    using var fs = new Font(font.FontFamily, Math.Max(1f, font.Size * small / size * 1.25f), FontStyle.Bold, GraphicsUnit.Pixel);
                    using var gb = new SolidBrush(Color.FromArgb(170, Glow));
                    tg.DrawString(c.ToString(), fs, gb, new RectangleF(0, 0, small, small), Centered);
                }
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.DrawImage(tiny, new Rectangle(0, 0, size, size));
            }
            using var hb = new SolidBrush(Head);
            g.DrawString(c.ToString(), font, hb, new RectangleF(_pad, _pad, _cell, _cell), Centered);
        }
        if (mirror) bmp.RotateFlip(RotateFlipType.RotateNoneFlipX);
        return bmp;
    }

    private void Reset(int i, bool initial = false)
    {
        // na starcie strumienie rozłożone po całej wysokości – ekran pełny od razu
        _y[i] = initial ? _rnd.Next(-_rows, _rows) : -_rnd.Next(0, _rows / 3 + 1);
        _depth[i] = _rnd.Next(10) switch { < 4 => 0, < 8 => 1, _ => 2 };
        float baseSpeed = _depth[i] switch { 0 => 0.75f, 1 => 0.55f, _ => 0.38f };
        _speed[i] = baseSpeed * (0.75f + (float)_rnd.NextDouble() * 0.5f);
        _lastRow[i] = int.MinValue;
    }

    private void Step() => Step(paint: true);

    private void Step(bool paint)
    {
        if (_cg is null) return;

        // powolne wygaszanie = długie ślady
        _cg.FillRectangle(_fade, 0, 0, _canvas!.Width, _canvas.Height);

        for (int i = 0; i < _y.Length; i++)
        {
            int col = i % _cols;
            _y[i] += _speed[i];
            int row = (int)_y[i];
            if (row == _lastRow[i]) continue;

            // poprzednia „głowa” staje się zielona, nowa jest jasna i świeci
            if (_lastRow[i] >= 0 && _lastRow[i] < _rows) DrawTrail(_depth[i], col, _lastRow[i]);
            if (row >= 0 && row < _rows) DrawHead(col, row);
            _lastRow[i] = row;

            if (row > _rows + _rnd.Next(0, _rows / 3 + 1)) Reset(i);
        }

        // znaki w śladach zmieniają się w trakcie, czasem któryś rozbłyskuje
        for (int k = 0; k < _cols; k++)
        {
            int i = _rnd.Next(_y.Length);
            int row = _lastRow[i] - 1 - _rnd.Next(0, _rows / 2 + 1);
            if (row < 0 || row >= _rows) continue;
            if (_rnd.Next(30) == 0) DrawHead(i % _cols, row);
            else DrawTrail(_depth[i], i % _cols, row);
        }

        if (paint) Invalidate();
    }

    private void DrawTrail(int depth, int col, int row)
    {
        var set = _trailGlyphs[depth];
        _cg!.DrawImageUnscaled(set[_rnd.Next(set.Length)], col * _cell, row * _cell);
    }

    private void DrawHead(int col, int row)
    {
        _cg!.FillRectangle(Brushes.Black, col * _cell, row * _cell, _cell, _cell);
        _cg.DrawImageUnscaled(_headGlyphs[_rnd.Next(_headGlyphs.Length)], col * _cell - _pad, row * _cell - _pad);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        if (_canvas is null) { g.Clear(Color.Black); return; }
        g.CompositingQuality = CompositingQuality.HighSpeed;
        g.DrawImageUnscaled(_canvas, 0, 0);
        DrawStatus(g);
    }

    private void DrawStatus(Graphics g)
    {
        var s = _status();
        float k = DeviceDpi / 96f;
        var accent = s.Urgent ? UrgentColor : TimeColor;

        if (_fTime is null)
        {
            _fTime = new Font(Theme.LightFamily, 84 * k, GraphicsUnit.Pixel);
            _fHead = new Font(Theme.SemiboldFamily, 18 * k, GraphicsUnit.Pixel);
            _fHint = new Font(Theme.TextFamily, 13 * k, GraphicsUnit.Pixel);
            using var icon = Theme.Icon(9);
            _fIcon = new Font(icon.FontFamily, 12 * k, GraphicsUnit.Pixel);
        }
        Font fTime = _fTime, fHead = _fHead!, fHint = _fHint!;

        const TextFormatFlags flags = TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix;
        string hint = L.Current.SaverHint;
        var szTime = TextRenderer.MeasureText(g, s.Time, fTime, Size.Empty, flags);
        // Stała szerokość: mierz wzorzec (cyfry → „0”, co najmniej „00:00:00”), a nie bieżący tekst
        string shape = new(s.Time.Select(c => char.IsDigit(c) ? '0' : c).ToArray());
        foreach (var t in new[] { shape, "00:00:00" })
            _timeW = Math.Max(_timeW, TextRenderer.MeasureText(g, t, fTime, Size.Empty, flags).Width);
        var szHead = TextRenderer.MeasureText(g, s.Header, fHead, Size.Empty, flags);
        var szHint = TextRenderer.MeasureText(g, hint, fHint, Size.Empty, flags);

        int pad = (int)(28 * k), gap = (int)(10 * k);
        int cs = (int)(30 * k), cm = (int)(8 * k); // przycisk ✕ i jego margines
        // nagłówek w górnym wierszu obok ✕ – po obu stronach zostaw na niego miejsce
        int w = Math.Max(Math.Max(_timeW = Math.Max(_timeW, szTime.Width), szHint.Width) + pad * 2,
                         szHead.Width + (cs + cm + gap) * 2);
        int h = szHead.Height + szTime.Height + szHint.Height + gap * 2 + pad * 2;
        var box = new Rectangle((ClientSize.Width - w) / 2, (ClientSize.Height - h) / 2, w, h);

        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (var path = Theme.RoundRect(box, 18 * k))
        using (var bg = new SolidBrush(Color.FromArgb(215, 0, 0, 0)))
        using (var pen = new Pen(Color.FromArgb(110, accent), Math.Max(1, k)))
        {
            g.FillPath(bg, path);
            g.DrawPath(pen, path);
        }

        int y = box.Top + pad;
        TextRenderer.DrawText(g, s.Header, fHead, new Point(box.Left + (w - szHead.Width) / 2, y), Color.FromArgb(200, 230, 205), flags);
        y += szHead.Height + gap;
        TextRenderer.DrawText(g, s.Time, fTime, new Point(box.Left + (w - szTime.Width) / 2, y), accent, flags);
        y += szTime.Height + gap;
        TextRenderer.DrawText(g, hint, fHint, new Point(box.Left + (w - szHint.Width) / 2, y), Color.FromArgb(120, 170, 130), flags);

        // ── Przycisk ✕ ──
        _closeRect = new Rectangle(box.Right - cs - cm, box.Top + cm, cs, cs);
        if (_closeHover)
        {
            using var path = Theme.RoundRect(_closeRect, 8 * k);
            using var b = new SolidBrush(Color.FromArgb(70, accent));
            g.FillPath(b, path);
        }
        TextRenderer.DrawText(g, Theme.GlyphClose, _fIcon!, _closeRect, _closeHover ? accent : Color.FromArgb(150, 190, 155),
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }

    // ── Wejście: zamyka tylko ✕ lub Esc; ruch myszy pokazuje kursor ──
    protected override void OnKeyDown(KeyEventArgs e)
    {
        e.Handled = true;
        if (e.KeyCode == Keys.Escape) CloseRequested?.Invoke(this, EventArgs.Empty);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left && _closeRect.Contains(e.Location)) CloseRequested?.Invoke(this, EventArgs.Empty);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        bool hover = _closeRect.Contains(e.Location);
        if (hover != _closeHover)
        {
            _closeHover = hover;
            Cursor = hover ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }
        // pierwszy MouseMove przychodzi przy pokazaniu okna – drobne drgnięcia ignoruj
        if (_mouseAt == Point.Empty) { _mouseAt = e.Location; return; }
        if (Math.Abs(e.X - _mouseAt.X) + Math.Abs(e.Y - _mouseAt.Y) > 3)
        {
            _mouseAt = e.Location;
            MouseActivity?.Invoke(this, EventArgs.Empty);
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        _closeHover = false;
        base.OnMouseLeave(e);
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _frame.Stop();
        _frame.Dispose();
        _cg?.Dispose();
        _canvas?.Dispose();
        foreach (var b in _headGlyphs.Concat(_trailGlyphs.SelectMany(t => t))) b.Dispose();
        _fade.Dispose();
        _fTime?.Dispose(); _fHead?.Dispose(); _fHint?.Dispose(); _fIcon?.Dispose();
        base.OnFormClosed(e);
    }
}
