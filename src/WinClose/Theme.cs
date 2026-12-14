using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;

namespace WinClose;

/// <summary>
/// Paleta kolorów, czcionki i pomocnicze funkcje rysowania / DWM.
/// </summary>
internal static class Theme
{
    // ── Kolory ──────────────────────────────────────────────
    public static readonly Color Bg           = Color.FromArgb(22, 22, 26);
    public static readonly Color Surface      = Color.FromArgb(34, 34, 40);
    public static readonly Color SurfaceHover = Color.FromArgb(44, 44, 52);
    public static readonly Color Border       = Color.FromArgb(56, 56, 66);
    public static readonly Color Text         = Color.FromArgb(240, 240, 245);
    public static readonly Color SubText      = Color.FromArgb(145, 145, 158);
    public static readonly Color Accent       = Color.FromArgb(108, 132, 255);
    public static readonly Color Danger       = Color.FromArgb(255, 92, 102);
    public static readonly Color Warning      = Color.FromArgb(250, 190, 70);

    // ── Glify (Segoe Fluent Icons / Segoe MDL2 Assets) ──────
    public const string GlyphPower    = "";
    public const string GlyphUp       = "";
    public const string GlyphDown     = "";
    public const string GlyphWarning  = "";
    public const string GlyphClock    = "";
    public const string GlyphRestart  = "";
    public const string GlyphSignOut  = "";
    public const string GlyphGlobe    = "";
    public const string GlyphCheck    = "";
    public const string GlyphRepeat   = "";
    public const string GlyphDelete   = "";
    public const string GlyphAdd      = "";
    public const string GlyphInfo     = "";
    public const string GlyphIdle     = "";
    public const string GlyphSleep    = ""; // QuietHours (księżyc)
    public const string GlyphClose    = "\uE8BB"; // ChromeClose
    public const string GlyphScreen   = "";
    public const string GlyphPhone    = "\uE8EA"; // CellPhone

    // ── Czcionki ────────────────────────────────────────────
    private static readonly HashSet<string> Installed =
        new(new InstalledFontCollection().Families.Select(f => f.Name), StringComparer.OrdinalIgnoreCase);

    private static string Pick(params string[] names) => names.FirstOrDefault(Installed.Contains) ?? "Segoe UI";

    private static readonly string FamText     = Pick("Segoe UI Variable Text", "Segoe UI");
    private static readonly string FamSemibold = Pick("Segoe UI Semibold", "Segoe UI");
    private static readonly string FamLight    = Pick("Segoe UI Light", "Segoe UI");
    private static readonly string FamIcon     = Pick("Segoe Fluent Icons", "Segoe MDL2 Assets");

    public static string TextFamily => FamText;
    public static string SemiboldFamily => FamSemibold;
    public static string LightFamily => FamLight;

    public static Font TextFont(float pt) => new(FamText, pt);
    public static Font Semibold(float pt) => new(FamSemibold, pt);
    public static Font Light(float pt) => new(FamLight, pt);
    public static Font Icon(float pt) => new(FamIcon, pt);

    // ── Rysowanie ───────────────────────────────────────────
    public static GraphicsPath RoundRect(RectangleF r, float radius)
    {
        var p = new GraphicsPath();
        float d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
        if (d <= 0) { p.AddRectangle(r); return p; }
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    public static Color Blend(Color a, Color b, float t) => Color.FromArgb(
        (int)(a.A + (b.A - a.A) * t), (int)(a.R + (b.R - a.R) * t),
        (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));

    public static Icon CreateAppIcon()
    {
        using var bmp = RenderAppIcon(64);
        return System.Drawing.Icon.FromHandle(bmp.GetHicon());
    }

    /// <summary>Ikona aplikacji (kółko w kolorze akcentu z symbolem zasilania) w zadanym rozmiarze.</summary>
    public static Bitmap RenderAppIcon(int size)
    {
        var bmp = new Bitmap(size, size);
        float k = size / 64f;
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        using var bg = new SolidBrush(Accent);
        g.FillEllipse(bg, 2 * k, 2 * k, 60 * k, 60 * k);
        using var f = new Font(FamIcon, 30 * k, GraphicsUnit.Pixel);
        using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        g.DrawString(GlyphPower, f, Brushes.White, new RectangleF(0, 2 * k, size, size), sf);
        return bmp;
    }

    // ── DWM (Windows 11) ────────────────────────────────────
    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

    private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
    private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
    private const int DWMWA_BORDER_COLOR = 34;
    private const int DWMWA_CAPTION_COLOR = 35;

    public static bool IsWin11 => Environment.OSVersion.Version.Build >= 22000;

    private static void Set(IntPtr h, int attr, int value)
    {
        try { DwmSetWindowAttribute(h, attr, ref value, sizeof(int)); } catch { /* starszy Windows */ }
    }

    private static int ColorRef(Color c) => c.R | (c.G << 8) | (c.B << 16);

    public static void DarkTitleBar(IntPtr h, Color caption)
    {
        Set(h, DWMWA_USE_IMMERSIVE_DARK_MODE, 1);
        Set(h, DWMWA_CAPTION_COLOR, ColorRef(caption));
    }

    [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
    private static extern int SetWindowTheme(IntPtr hwnd, string? app, string? idList);

    /// <summary>Ciemne paski przewijania (Windows 10 1809+).</summary>
    public static void DarkScrollbars(IntPtr h) { try { SetWindowTheme(h, "DarkMode_Explorer", null); } catch { } }

    public static void RoundCorners(IntPtr h) => Set(h, DWMWA_WINDOW_CORNER_PREFERENCE, 2 /*DWMWCP_ROUND*/);

    public static void BorderColor(IntPtr h, Color c) => Set(h, DWMWA_BORDER_COLOR, ColorRef(c));
}
