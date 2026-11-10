using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace WinClose;

/// <summary>Co wygaszacz pokazuje na środku ekranu.</summary>
internal sealed record RainStatus(string Header, string Time, bool Urgent);

/// <summary>
/// Wygaszacz „cyfrowy deszcz” na czas odliczania: pełny ekran na każdym monitorze, spadające znaki
/// i pozostały czas na środku. Dowolny ruch myszy lub klawisz zamyka wygaszacz (odliczanie trwa dalej).
/// </summary>
internal sealed class DigitalRain
{
    private readonly List<DigitalRainForm> _forms = [];
    private readonly System.Windows.Forms.Timer _watch = new() { Interval = 100 };
    private readonly DateTime _shownAt = DateTime.Now;
    private uint? _baseline;
    private bool _closed;

    public event EventHandler? Closed;

    private DigitalRain(Func<RainStatus> status)
    {
        foreach (var screen in Screen.AllScreens)
        {
            var f = new DigitalRainForm(screen, status);
            f.UserInput += (_, _) => Close();
            _forms.Add(f);
        }
        _watch.Tick += (_, _) => WatchInput();
    }

    public static DigitalRain Start(Func<RainStatus> status)
    {
        var rain = new DigitalRain(status);
        foreach (var f in rain._forms) f.Show();
        rain._forms.FirstOrDefault(f => f.IsPrimary)?.Activate(); // klawisze trafiają do wygaszacza
        Cursor.Hide();
        rain._watch.Start();
        return rain;
    }

    /// <summary>Aktywność w dowolnym miejscu systemu (także poza oknami wygaszacza) zamyka go.</summary>
    private void WatchInput()
    {
        // krótka chwila na „uspokojenie” – kliknięcie, którym uruchomiono wygaszacz, go nie zamyka
        if ((DateTime.Now - _shownAt).TotalMilliseconds < 700) return;
        uint tick = Automation.LastInputTick();
        _baseline ??= tick;
        if (tick != _baseline) Close();
    }

    public void Close()
    {
        if (_closed) return;
        _closed = true;
        _watch.Stop();
        _watch.Dispose();
        Cursor.Show();
        foreach (var f in _forms) f.Close();
        Closed?.Invoke(this, EventArgs.Empty);
    }
}

/// <summary>Jedno okno wygaszacza (jeden monitor).</summary>
internal sealed class DigitalRainForm : Form
{
    // Katakana półszerokości (część lustrzanie odbita), cyfry i kilka symboli
    private const string Charset = "ｦｱｳｴｵｶｷｹｺｻｼｽｾｿﾀﾂﾃﾅﾆﾇﾈﾊﾋﾎﾏﾐﾑﾒﾓﾔﾕﾗﾘﾜ0123456789Z:.\"=*+-<>¦|";
    private static readonly Color Head = Color.FromArgb(215, 255, 220);
    private static readonly Color Trail = Color.FromArgb(40, 230, 90);
    private static readonly Color TimeColor = Color.FromArgb(140, 255, 160);
    private static readonly Color UrgentColor = Color.FromArgb(255, 95, 95);

    private readonly Func<RainStatus> _status;
    private readonly System.Windows.Forms.Timer _frame = new() { Interval = 40 };
    private readonly Random _rnd = new();
    private Bitmap? _canvas;
    private Graphics? _cg;
    private Bitmap[] _headGlyphs = [], _trailGlyphs = [];
    private int _cell, _rows;
    private float[] _y = [], _speed = [];
    private int[] _lastRow = [];
    private Point _mouseAt = Point.Empty;
    private Font? _fTime, _fHead, _fHint;

    public event EventHandler? UserInput;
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
        _frame.Start();
    }

    private void Setup()
    {
        float scale = DeviceDpi / 96f;
        _cell = Math.Max(12, (int)(18 * scale));
        int cols = ClientSize.Width / _cell + 1;
        _rows = ClientSize.Height / _cell + 1;

        _canvas = new Bitmap(ClientSize.Width, ClientSize.Height, PixelFormat.Format32bppPArgb);
        _cg = Graphics.FromImage(_canvas);
        _cg.Clear(Color.Black);
        _cg.CompositingQuality = CompositingQuality.HighSpeed;
        _cg.InterpolationMode = InterpolationMode.NearestNeighbor;

        using var font = new Font(PickFont(), _cell * 0.72f, GraphicsUnit.Pixel);
        _headGlyphs = Charset.Select((c, i) => Glyph(c, font, Head, mirror: i % 3 == 0 && c > 0xFF00)).ToArray();
        _trailGlyphs = Charset.Select((c, i) => Glyph(c, font, Trail, mirror: i % 3 == 0 && c > 0xFF00)).ToArray();

        _y = new float[cols];
        _speed = new float[cols];
        _lastRow = new int[cols];
        for (int i = 0; i < cols; i++) Reset(i, initial: true);
    }

    private static string PickFont()
    {
        foreach (var name in new[] { "MS Gothic", "Yu Gothic", "Consolas" })
            using (var f = new Font(name, 10))
                if (f.Name == name) return name;
        return FontFamily.GenericMonospace.Name;
    }

    private Bitmap Glyph(char c, Font font, Color color, bool mirror)
    {
        var bmp = new Bitmap(_cell, _cell, PixelFormat.Format32bppPArgb);
        using (var g = Graphics.FromImage(bmp))
        {
            g.Clear(Color.Black);
            // GDI (TextRenderer) dobiera czcionkę zastępczą dla katakany, jeśli wybrana jej nie ma
            TextRenderer.DrawText(g, c.ToString(), font, new Rectangle(0, 0, _cell, _cell), color, Color.Black,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
        }
        if (mirror) bmp.RotateFlip(RotateFlipType.RotateNoneFlipX);
        return bmp;
    }

    private void Reset(int col, bool initial = false)
    {
        _y[col] = initial ? -_rnd.Next(0, _rows * 2) : -_rnd.Next(0, _rows / 2 + 1);
        _speed[col] = 0.35f + (float)_rnd.NextDouble() * 0.65f;
        _lastRow[col] = int.MinValue;
    }

    private void Step()
    {
        if (_cg is null) return;

        // wygaszanie śladu
        using (var fade = new SolidBrush(Color.FromArgb(24, 0, 0, 0)))
            _cg.FillRectangle(fade, 0, 0, _canvas!.Width, _canvas.Height);

        for (int col = 0; col < _y.Length; col++)
        {
            _y[col] += _speed[col];
            int row = (int)_y[col];
            if (row == _lastRow[col]) continue;

            // poprzednia „głowa” staje się zielona, nowa jest jasna
            if (_lastRow[col] >= 0) DrawCell(_trailGlyphs, col, _lastRow[col]);
            if (row >= 0 && row < _rows) DrawCell(_headGlyphs, col, row);
            _lastRow[col] = row;

            if (row > _rows + _rnd.Next(0, _rows / 2 + 1)) Reset(col);
        }

        // przypadkowe migotanie znaków w śladach
        for (int i = 0; i < _y.Length / 6; i++)
        {
            int col = _rnd.Next(_y.Length);
            int row = _lastRow[col] - 1 - _rnd.Next(0, 12);
            if (row >= 0 && row < _rows) DrawCell(_trailGlyphs, col, row, alpha: 0.6f);
        }

        Invalidate();
    }

    private void DrawCell(Bitmap[] set, int col, int row, float alpha = 1f)
    {
        var glyph = set[_rnd.Next(set.Length)];
        var dest = new Rectangle(col * _cell, row * _cell, _cell, _cell);
        if (alpha >= 1f) { _cg!.DrawImageUnscaled(glyph, dest.Location); return; }
        using var ia = new ImageAttributes();
        ia.SetColorMatrix(new ColorMatrix { Matrix33 = alpha });
        _cg!.DrawImage(glyph, dest, 0, 0, _cell, _cell, GraphicsUnit.Pixel, ia);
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
        }
        Font fTime = _fTime, fHead = _fHead!, fHint = _fHint!;

        const TextFormatFlags flags = TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix;
        string hint = L.Current.SaverHint;
        var szTime = TextRenderer.MeasureText(g, s.Time, fTime, Size.Empty, flags);
        var szHead = TextRenderer.MeasureText(g, s.Header, fHead, Size.Empty, flags);
        var szHint = TextRenderer.MeasureText(g, hint, fHint, Size.Empty, flags);

        int pad = (int)(28 * k), gap = (int)(10 * k);
        int w = Math.Max(szTime.Width, Math.Max(szHead.Width, szHint.Width)) + pad * 2;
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
    }

    // ── Wejście: zamknij przy klawiszu / kliknięciu / ruchu myszy ──
    protected override void OnKeyDown(KeyEventArgs e) { e.Handled = true; UserInput?.Invoke(this, EventArgs.Empty); }
    protected override void OnMouseDown(MouseEventArgs e) => UserInput?.Invoke(this, EventArgs.Empty);
    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (_mouseAt == Point.Empty) { _mouseAt = e.Location; return; }
        if (Math.Abs(e.X - _mouseAt.X) + Math.Abs(e.Y - _mouseAt.Y) > 6) UserInput?.Invoke(this, EventArgs.Empty);
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _frame.Stop();
        _frame.Dispose();
        _cg?.Dispose();
        _canvas?.Dispose();
        foreach (var b in _headGlyphs.Concat(_trailGlyphs)) b.Dispose();
        _fTime?.Dispose(); _fHead?.Dispose(); _fHint?.Dispose();
        base.OnFormClosed(e);
    }
}
