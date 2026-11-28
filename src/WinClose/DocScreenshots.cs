#if DEBUG
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace WinClose;

/// <summary>
/// Tylko Debug: generuje zrzuty ekranu do pomocy CHM (docs/help/images).
/// Uruchomienie: WinClose.exe --doc-screenshots &lt;katalog&gt;
/// Okna odliczania działają w trybie <see cref="CountdownForm.Preview"/> – nic nie jest planowane ani wykonywane.
/// </summary>
internal static class DocScreenshots
{
    public static void Run(string dir, string lang)
    {
        Directory.CreateDirectory(dir);
        L.Use(lang);
        using (var logo = Theme.RenderAppIcon(128)) logo.Save(Path.Combine(dir, "app-icon.png"), ImageFormat.Png);

        var main = new MainForm { StartPosition = FormStartPosition.Manual, Location = new Point(160, 80), TopMost = true };
        main.Shown += async (_, _) =>
        {
            try
            {
                await Shot(dir, "main-window", main);

                main.Prefill(new CliOptions { Action = PowerAction.Restart, In = TimeSpan.FromMinutes(90) });
                await Shot(dir, "main-restart-delay", main);

                main.Prefill(new CliOptions { Action = PowerAction.Logoff, At = new TimeOnly(23, 0) });
                await Shot(dir, "main-signout", main);

                main.Prefill(new CliOptions { Action = PowerAction.Sleep, In = TimeSpan.FromMinutes(45) });
                await Shot(dir, "main-sleep", main);

                main.Prefill(new CliOptions { Action = PowerAction.Shutdown, At = new TimeOnly(22, 30) });
                await Task.Delay(400);
                var menu = main.ShowLanguageMenu();
                await Shot(dir, "language-menu", main, menu);
                menu.Close();

                var auto = new AutomationForm(new AutomationSettings
                {
                    Recurring =
                    [
                        new RecurringAction { Action = PowerAction.Shutdown, Hour = 23, Minute = 0, Days = 0b0011111, WarningMinutes = 5 },
                        new RecurringAction { Action = PowerAction.Sleep, Hour = 1, Minute = 0, Days = 0b1100000, WarningMinutes = 2 },
                    ],
                    IdleLogoff = true, IdleMinutes = 30, IdleWarningSeconds = 60,
                }) { StartPosition = FormStartPosition.Manual, Location = new Point(600, 80), TopMost = true };
                auto.Show();
                await Shot(dir, "automation", auto, wait: 700);
                auto.Close();

                main.Hide();

                var cd = new CountdownForm(PowerAction.Shutdown, DateTime.Now.AddMinutes(84).AddSeconds(17)) { Preview = true };
                cd.Show();
                await Shot(dir, "countdown", cd, wait: 900);
                cd.ShowConfirm();
                await Shot(dir, "countdown-confirm", cd);
                cd.ForceClose();

                var idle = new CountdownForm(PowerAction.Logoff, DateTime.Now.AddSeconds(47)) { Preview = true, Status = L.Current.IdleStatus };
                idle.Show();
                await Shot(dir, "countdown-idle", idle, wait: 900);
                idle.ForceClose();

                var urgent = new CountdownForm(PowerAction.Restart, DateTime.Now.AddSeconds(42)) { Preview = true };
                urgent.Show();
                await Shot(dir, "countdown-urgent", urgent, wait: 900);
                urgent.ForceClose();

                var sv = new CountdownForm(PowerAction.Shutdown, DateTime.Now.AddMinutes(12).AddSeconds(5)) { Preview = true };
                sv.Show();
                await Task.Delay(600);
                sv.ShowSaver();
                await Task.Delay(4000);
                ScreenShot(dir, "screensaver", 1280);
                sv.ForceClose();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.ToString(), "DocScreenshots");
            }
            finally
            {
                Application.Exit();
            }
        };
        Application.Run(main);
    }

    private static async Task Shot(string dir, string name, Form form, Control? extra = null, int wait = 500)
    {
        form.Refresh();
        await Task.Delay(wait);

        var r = Bounds(form.Handle);
        if (extra is { IsHandleCreated: true, Visible: true }) r = Rectangle.Union(r, Bounds(extra.Handle));

        using var bmp = new Bitmap(r.Width, r.Height);
        using (var g = Graphics.FromImage(bmp))
            g.CopyFromScreen(r.Location, Point.Empty, r.Size);
        bmp.Save(Path.Combine(dir, name + ".png"), ImageFormat.Png);
    }

    /// <summary>Zrzut ekranu głównego pomniejszony do podanej szerokości.</summary>
    private static void ScreenShot(string dir, string name, int width)
    {
        var r = Screen.PrimaryScreen!.Bounds;
        using var full = new Bitmap(r.Width, r.Height);
        using (var g = Graphics.FromImage(full))
            g.CopyFromScreen(r.Location, Point.Empty, r.Size);
        int h = r.Height * width / r.Width;
        using var small = new Bitmap(width, h);
        using (var g = Graphics.FromImage(small))
        {
            g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
            g.DrawImage(full, 0, 0, width, h);
        }
        small.Save(Path.Combine(dir, name + ".png"), ImageFormat.Png);
    }

    // Widoczne granice okna (bez niewidocznej ramki do zmiany rozmiaru)
    private static Rectangle Bounds(IntPtr h)
    {
        if (DwmGetWindowAttribute(h, 9 /*DWMWA_EXTENDED_FRAME_BOUNDS*/, out RECT rc, Marshal.SizeOf<RECT>()) != 0)
            GetWindowRect(h, out rc);
        return Rectangle.FromLTRB(rc.L, rc.T, rc.R, rc.B);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT { public int L, T, R, B; }

    [DllImport("dwmapi.dll")]
    private static extern int DwmGetWindowAttribute(IntPtr hwnd, int attr, out RECT value, int size);

    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(IntPtr hwnd, out RECT rect);
}
#endif
