using System.Diagnostics;

namespace WinClose;

/// <summary>
/// Agent w tle (WinClose.exe --background): ikona w zasobniku, cykliczne akcje
/// i wylogowanie po bezczynności. Jedna instancja na sesję użytkownika.
/// </summary>
internal sealed class Agent : ApplicationContext
{
    private readonly Mutex _mutex;
    private readonly EventWaitHandle _reload;
    private readonly NotifyIcon _tray;
    private readonly System.Windows.Forms.Timer _timer;
    /// <summary>Akcja (rodzaj+godzina) → dzień, w którym już wystartowała; przetrwa przeładowanie ustawień.</summary>
    private readonly Dictionary<string, DateTime> _firedOn = [];
    private AutomationSettings _settings = new();
    private CountdownForm? _countdown;

    public static void Run()
    {
        var mutex = new Mutex(true, Automation.AgentMutexName, out bool created);
        if (!created)
        {
            // agent już działa – tylko poproś go o przeładowanie ustawień
            mutex.Dispose();
            Automation.SignalReload();
            return;
        }
        if (!Automation.Load().AnyEnabled)
        {
            // nic do roboty (np. wpis autostartu po wyłączeniu automatyzacji)
            Automation.SetAutostart(false);
            mutex.ReleaseMutex();
            mutex.Dispose();
            return;
        }
        Application.Run(new Agent(mutex));
    }

    private Agent(Mutex mutex)
    {
        _mutex = mutex;
        _reload = new EventWaitHandle(false, EventResetMode.AutoReset, Automation.ReloadEventName);

        _tray = new NotifyIcon { Icon = Theme.CreateAppIcon(), Visible = true };
        _tray.DoubleClick += (_, _) => Launch("--automation");

        _timer = new System.Windows.Forms.Timer { Interval = 1000 };
        _timer.Tick += (_, _) => Tick();

        Reload();
        _timer.Start();
    }

    private void Reload()
    {
        L.Use(Settings.Language);
        _settings = Automation.Load();

        if (!_settings.AnyEnabled)
        {
            ExitThread();
            return;
        }

        var menu = new ContextMenuStrip { Renderer = new DarkMenuRenderer(), ShowImageMargin = false, Font = Theme.TextFont(9.5f) };
        menu.Items.Add(L.Current.TrayOpen, null, (_, _) => Launch(""));
        menu.Items.Add(L.Current.TrayAutomation, null, (_, _) => Launch("--automation"));
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(L.Current.TrayExit, null, (_, _) => ExitThread());
        _tray.ContextMenuStrip?.Dispose();
        _tray.ContextMenuStrip = menu;
        _tray.Text = Truncate($"WinClose – {L.Current.AutomationSummary(_settings)}", 127);
    }

    private static string Truncate(string s, int max) => s.Length <= max ? s : s[..(max - 1)] + "…";

    private static void Launch(string args)
    {
        try { Process.Start(new ProcessStartInfo(Environment.ProcessPath!, args) { UseShellExecute = false }); }
        catch { /* ignoruj */ }
    }

    private void Tick()
    {
        if (_reload.WaitOne(0)) Reload();
        if (!_settings.AnyEnabled || _countdown is not null) return;

        CheckRecurring();
        if (_countdown is null) CheckIdle();
    }

    private void CheckRecurring()
    {
        var now = DateTime.Now;
        foreach (var r in _settings.Recurring)
        {
            if (!r.Enabled || !r.RunsOn(now.DayOfWeek)) continue;

            var at = now.Date.AddHours(r.Hour).AddMinutes(r.Minute);
            var warnFrom = at.AddMinutes(-Math.Clamp(r.WarningMinutes, 1, 60));
            // Tylko w oknie [ostrzeżenie, godzina) – po restarcie/zalogowaniu po czasie akcja nie powtarza się.
            if (now < warnFrom || now >= at) continue;
            string key = $"{r.Action}|{r.Hour}:{r.Minute}";
            if (_firedOn.TryGetValue(key, out var day) && day == now.Date) continue;
            _firedOn[key] = now.Date;

            int seconds = (int)Math.Ceiling((at - now).TotalSeconds);
            try
            {
                ShutdownService.Schedule(r.Action, seconds);
            }
            catch (Exception ex)
            {
                _tray.ShowBalloonTip(10000, L.Current.ErrorTitle, ex.Message, ToolTipIcon.Error);
                continue;
            }
            ShowCountdown(new CountdownForm(r.Action, now.AddSeconds(seconds)));
            return;
        }
    }

    private void CheckIdle()
    {
        if (!_settings.IdleLogoff) return;
        if (Automation.IdleTime() < TimeSpan.FromMinutes(Math.Max(1, _settings.IdleMinutes))) return;

        int warn = Math.Clamp(_settings.IdleWarningSeconds, 10, 99);
        ShowCountdown(new CountdownForm(PowerAction.Logoff, DateTime.Now.AddSeconds(warn))
        {
            CancelOnInput = true,
            Status = L.Current.IdleStatus,
        });
    }

    private void ShowCountdown(CountdownForm form)
    {
        _countdown = form;
        form.FormClosed += (_, _) => _countdown = null;
        form.Show();
    }

    protected override void ExitThreadCore()
    {
        _timer.Stop();
        _tray.Visible = false;
        _tray.Dispose();
        _reload.Dispose();
        _mutex.ReleaseMutex();
        _mutex.Dispose();
        base.ExitThreadCore();
    }
}
