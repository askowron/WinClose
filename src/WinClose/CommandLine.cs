using System.Globalization;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

namespace WinClose;

/// <summary>Parametry wiersza poleceń.</summary>
internal sealed class CliOptions
{
    public PowerAction? Action { get; set; }
    public TimeOnly? At { get; set; }
    public TimeSpan? In { get; set; }
    public string? Lang { get; set; }
    public bool Cancel { get; set; }
    public bool Help { get; set; }
    public bool NoWindow { get; set; }
    public bool Background { get; set; }
    public bool Automation { get; set; }

    // ── Zdalne sterowanie / usługa ──
    public bool Service { get; set; }           // uruchom hosta jako usługę Windows (SCM)
    public bool RemoteForeground { get; set; }  // uruchom hosta w pierwszym planie (testy)
    public bool InstallService { get; set; }
    public bool UninstallService { get; set; }
    public bool StartService { get; set; }
    public bool StopService { get; set; }
    public bool PairingCode { get; set; }       // wypisz ładunek kodu QR (JSON)
    public bool RotateToken { get; set; }
    public bool RelayOff { get; set; }
    public string? RelayProjectId { get; set; }
    public string? RelayApiKey { get; set; }

    /// <summary>Konfiguracja relay podana (--relay) – wymaga obu wartości.</summary>
    public bool RelayConfigured => RelayProjectId is not null && RelayApiKey is not null;

    /// <summary>Podano akcję i czas → planuj od razu, bez okna ustawień.</summary>
    public bool IsComplete => Action is not null && (At is not null || In is not null);

    /// <summary>Docelowy moment wykonania (null, gdy nie podano czasu).</summary>
    public DateTime? Target()
    {
        var now = DateTime.Now;
        if (In is TimeSpan d) return now + d;
        if (At is TimeOnly t)
        {
            var dt = now.Date + t.ToTimeSpan();
            return dt <= now ? dt.AddDays(1) : dt;
        }
        return null;
    }
}

internal static partial class CommandLine
{
    public const string Usage = """
        WinClose – scheduled forced shutdown / restart / sign-out / sleep

        Usage:
          WinClose.exe [action] [time] [options]

        Actions:
          shutdown | s            shut down
          restart  | r            restart
          logoff   | l            sign out (aliases: logout, signout)
          sleep    | z            sleep (aliases: suspend, standby)

        Time (positional or with an option):
          --at HH:mm              at a clock time (tomorrow if already passed), e.g. 22:30
          --in <duration>         after a delay: 90 | 45m | 1h30m | 2h | 1d2h | 90s | 1:30
          HH:mm                   positional value with ':' = clock time
          <duration>              any other positional value = delay

        Options:
          --no-window             schedule and exit without the countdown window
                                  (shutdown / restart only – sign-out and sleep need WinClose running)
          --cancel | -a           cancel a scheduled shutdown / restart and exit
          --lang <code>           UI language for this run: en pl de fr es it pt ru zh ja
          --automation            open the Automation window (recurring actions, idle sign-out)
          --background            run the automation agent in the notification area
                                  (started automatically with Windows when automation is on)
          --help | -h | /?        show this help

        Remote control (Windows service + WinCloseRemote phone app):
          --install-service       install the WinCloseRemote service and start it (admin)
          --uninstall-service     stop and remove the service (admin)
          --start-service         start the service (admin)
          --stop-service          stop the service (admin)
          --remote-service        run the remote host as a service (used by SCM; runs in
                                  the foreground when started manually)
          --remote-host           run the remote host in the foreground (testing, no service)
          --pairing-code          print the QR pairing payload (JSON) for WinCloseRemote
          --rotate-token          generate a new pairing token (admin when the service exists)
          --relay <projectId> <apiKey>
                                  enable the Firebase/Firestore cloud relay (admin); the
                                  phone then works outside your LAN and execution is immediate
          --relay-off             disable the cloud relay (admin)

        With both an action and a time the countdown starts immediately.
        With only one of them the settings window opens pre-filled.

        Examples:
          WinClose.exe shutdown 22:30
          WinClose.exe restart --in 45m
          WinClose.exe logoff 1h30m --lang en
          WinClose.exe s 2h --no-window
          WinClose.exe --cancel

        Exit codes: 0 OK, 1 shutdown.exe error, 2 invalid arguments.
        """;

    /// <summary>Parsuje argumenty; przy błędzie zwraca null i komunikat w <paramref name="error"/>.</summary>
    public static CliOptions? Parse(string[] args, out string? error)
    {
        var o = new CliOptions();
        error = null;

        for (int i = 0; i < args.Length; i++)
        {
            string raw = args[i];
            string a = raw.ToLowerInvariant();

            // --opt=value
            string? inline = null;
            int eq = a.IndexOf('=');
            if (eq > 0 && IsOption(a)) { inline = raw[(eq + 1)..]; a = a[..eq]; }

            string? Value()
            {
                if (inline is not null) return inline;
                return i + 1 < args.Length ? args[++i] : null;
            }

            switch (a)
            {
                case "-h" or "--help" or "/?" or "/h" or "-?":
                    o.Help = true;
                    break;

                case "-a" or "/a" or "--cancel" or "--abort":
                    o.Cancel = true;
                    break;

                case "--background":
                    o.Background = true;
                    break;

                case "--service" or "--remote-service":
                    o.Service = true;
                    break;

                case "--remote-host":
                    o.RemoteForeground = true;
                    break;

                case "--install-service":
                    o.InstallService = true;
                    break;

                case "--uninstall-service":
                    o.UninstallService = true;
                    break;

                case "--start-service":
                    o.StartService = true;
                    break;

                case "--stop-service":
                    o.StopService = true;
                    break;

                case "--pairing-code":
                    o.PairingCode = true;
                    break;

                case "--rotate-token" or "--new-pairing-token":
                    o.RotateToken = true;
                    break;

                case "--relay-off":
                    o.RelayOff = true;
                    break;

                case "--relay":
                {
                    o.RelayProjectId = Value();
                    o.RelayApiKey = Value();
                    if (o.RelayProjectId is null || o.RelayApiKey is null)
                        return Fail(out error, "--relay requires <projectId> and <apiKey>.");
                    break;
                }

                case "--automation":
                    o.Automation = true;
                    break;

                case "--no-window" or "--nowindow" or "--quiet" or "-q":
                    o.NoWindow = true;
                    break;

                case "--lang" or "/lang":
                    o.Lang = Value();
                    if (o.Lang is null) return Fail(out error, "--lang requires a language code.");
                    if (L.Find(o.Lang) is null) return Fail(out error, $"Unknown language: {o.Lang}");
                    break;

                case "--at" or "/at":
                {
                    var v = Value();
                    if (v is null || ParseClock(v) is not TimeOnly t)
                        return Fail(out error, $"Invalid --at value: {v ?? "(missing)"}. Expected HH:mm.");
                    if (!SetTime(o, at: t, null, out error)) return null;
                    break;
                }

                case "--in" or "/in":
                {
                    var v = Value();
                    if (v is null || ParseDuration(v) is not TimeSpan d)
                        return Fail(out error, $"Invalid --in value: {v ?? "(missing)"}. Examples: 90, 45m, 1h30m.");
                    if (!SetTime(o, null, d, out error)) return null;
                    break;
                }

                default:
                    if (IsOption(a)) return Fail(out error, $"Unknown option: {raw}");

                    if (ParseAction(a) is PowerAction act)
                    {
                        if (o.Action is not null) return Fail(out error, "More than one action given.");
                        o.Action = act;
                    }
                    else if (a.Contains(':') && ParseClock(a) is TimeOnly t)
                    {
                        if (!SetTime(o, t, null, out error)) return null;
                    }
                    else if (ParseDuration(a) is TimeSpan d)
                    {
                        if (!SetTime(o, null, d, out error)) return null;
                    }
                    else return Fail(out error, $"Unrecognized argument: {raw}");
                    break;
            }
        }

        if (o.NoWindow && o.Action is PowerAction appAction && !appAction.ScheduledBySystem())
            return Fail(out error, $"--no-window cannot be used with {appAction.ToString().ToLowerInvariant()}: WinClose must keep running to perform it.");
        if (o.NoWindow && !o.IsComplete && !o.Cancel && !o.Help)
            return Fail(out error, "--no-window requires an action and a time.");

        int serviceOps = (o.Service ? 1 : 0) + (o.RemoteForeground ? 1 : 0) +
                         (o.InstallService ? 1 : 0) + (o.UninstallService ? 1 : 0) +
                         (o.StartService ? 1 : 0) + (o.StopService ? 1 : 0) +
                         (o.PairingCode ? 1 : 0) + (o.RotateToken ? 1 : 0) +
                         (o.RelayConfigured ? 1 : 0) + (o.RelayOff ? 1 : 0);
        if (serviceOps > 1)
            return Fail(out error, "Only one service / remote operation can be given at a time.");

        return o;
    }

    private static bool IsOption(string a) => a.StartsWith('-') || (a.StartsWith('/') && a.Length > 1);

    private static CliOptions? Fail(out string? error, string message) { error = message; return null; }

    private static bool SetTime(CliOptions o, TimeOnly? at, TimeSpan? delay, out string? error)
    {
        error = null;
        if (o.At is not null || o.In is not null) { error = "More than one time given."; return false; }
        if (delay is TimeSpan d && (d <= TimeSpan.Zero || d.TotalSeconds > ShutdownService.MaxSeconds))
        {
            error = "Delay must be greater than 0.";
            return false;
        }
        o.At = at;
        o.In = delay;
        return true;
    }

    private static PowerAction? ParseAction(string a) => a switch
    {
        "shutdown" or "s" or "poweroff" or "off" => PowerAction.Shutdown,
        "restart" or "r" or "reboot" => PowerAction.Restart,
        "logoff" or "l" or "logout" or "signout" or "sign-out" => PowerAction.Logoff,
        "sleep" or "z" or "suspend" or "standby" => PowerAction.Sleep,
        _ => null,
    };

    private static TimeOnly? ParseClock(string s) =>
        TimeOnly.TryParseExact(s.Trim(), ["H:mm", "HH:mm", "H.mm", "HH.mm", "H:mm:ss", "HH:mm:ss"],
                               CultureInfo.InvariantCulture, DateTimeStyles.None, out var t) ? t : null;

    /// <summary>„90” (minuty), „45m”, „1h30m”, „2h”, „1d2h”, „90s”, „1:30” (h:mm).</summary>
    public static TimeSpan? ParseDuration(string s)
    {
        s = s.Trim().ToLowerInvariant();
        if (s.Length == 0) return null;

        if (int.TryParse(s, NumberStyles.None, CultureInfo.InvariantCulture, out int minutes))
            return TimeSpan.FromMinutes(minutes);

        var hm = Regex.Match(s, @"^(\d+):([0-5]?\d)$");
        if (hm.Success)
            return new TimeSpan(int.Parse(hm.Groups[1].Value), int.Parse(hm.Groups[2].Value), 0);

        var m = DurationRegex().Match(s);
        if (!m.Success || m.Length == 0) return null;
        long Part(string g) => m.Groups[g].Success ? long.Parse(m.Groups[g].Value) : 0;
        long total = Part("d") * 86400 + Part("h") * 3600 + Part("m") * 60 + Part("s");
        return total > ShutdownService.MaxSeconds ? null : TimeSpan.FromSeconds(total);
    }

    [GeneratedRegex(@"^(?:(?<d>\d+)d)?(?:(?<h>\d+)h)?(?:(?<m>\d+)(?:m|min))?(?:(?<s>\d+)s)?$")]
    private static partial Regex DurationRegex();

    // ── Wyjście: konsola rodzica (gdy uruchomiono z cmd/PowerShell) lub okno komunikatu ──

    [DllImport("kernel32.dll")]
    private static extern bool AttachConsole(int processId);

    private static bool? _console;

    /// <param name="consoleOnly">true = bez konsoli nic nie pokazuj (np. uruchomienie z Harmonogramu zadań).</param>
    public static void Print(string text, bool isError = false, bool consoleOnly = false)
    {
        _console ??= AttachConsole(-1 /*ATTACH_PARENT_PROCESS*/);
        if (_console == true)
        {
            var w = isError ? Console.Error : Console.Out;
            w.WriteLine();
            w.WriteLine(text);
            w.Flush();
        }
        else if (!consoleOnly)
        {
            MessageBox.Show(text, "WinClose", MessageBoxButtons.OK,
                isError ? MessageBoxIcon.Error : MessageBoxIcon.Information);
        }
    }
}
