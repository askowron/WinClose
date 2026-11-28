using System.Diagnostics;
using System.Runtime.InteropServices;

namespace WinClose;

/// <summary>Akcja systemowa wykonywana o zadanym czasie.</summary>
internal enum PowerAction
{
    Shutdown,
    Restart,
    Logoff,
    Sleep,
}

internal static class PowerActionExt
{
    public static string Glyph(this PowerAction a) => a switch
    {
        PowerAction.Restart => Theme.GlyphRestart,
        PowerAction.Logoff => Theme.GlyphSignOut,
        PowerAction.Sleep => Theme.GlyphSleep,
        _ => Theme.GlyphPower,
    };

    /// <summary>
    /// Wyłączenie i restart planuje Windows (shutdown /t). Wylogowanie i uśpienie
    /// wykonuje sama aplikacja w chwili upływu czasu – musi wtedy działać.
    /// </summary>
    public static bool ScheduledBySystem(this PowerAction a) => a is PowerAction.Shutdown or PowerAction.Restart;
}

/// <summary>
/// Wrapper na systemowe polecenie shutdown.exe.
/// </summary>
internal static class ShutdownService
{
    /// <summary>Maksymalny czas akceptowany przez shutdown /t (10 lat).</summary>
    public const int MaxSeconds = 315_360_000;

    /// <summary>
    /// Planuje wymuszone zamknięcie / restart systemu:
    ///   /s, /r – zamknięcie, ponowne uruchomienie
    ///   /f     – wymuszenie zamknięcia aplikacji bez ostrzeżenia (ignoruje programy blokujące zamknięcie)
    ///   /t     – opóźnienie w sekundach
    ///   /d     – powód: planowane (p), Inne (0:0)
    /// Wylogowanie (/l) nie obsługuje /t, a shutdown.exe nie usypia – obie akcje
    /// wykonuje aplikacja w chwili upływu czasu.
    /// </summary>
    public static void Schedule(PowerAction action, int seconds)
    {
        if (seconds < 0) seconds = 0;
        if (seconds > MaxSeconds) seconds = MaxSeconds;

        // Usuń ewentualne wcześniej zaplanowane zamknięcie (inaczej shutdown zwraca błąd 1190).
        Run("/a", throwOnError: false);

        if (!action.ScheduledBySystem()) return;

        string sw = action == PowerAction.Restart ? "/r" : "/s";
        Run($"{sw} /f /t {seconds} /d p:0:0 /c \"{L.Current.CommentText(action)}\"", throwOnError: true);
    }

    /// <summary>Natychmiastowe wykonanie akcji (wylogowanie, uśpienie lub zabezpieczenie po upływie czasu).</summary>
    public static void ExecuteNow(PowerAction action)
    {
        if (action == PowerAction.Sleep)
        {
            // Uśpienie (S3 / Modern Standby); przy włączonej hibernacji hybrydowej Windows zrobi uśpienie hybrydowe.
            SetSuspendState(false, false, false);
            return;
        }
        Run(action switch
        {
            PowerAction.Restart => "/r /f /t 0",
            PowerAction.Logoff => "/l /f",
            _ => "/s /f /t 0",
        }, throwOnError: false);
    }

    [DllImport("powrprof.dll", SetLastError = true)]
    private static extern bool SetSuspendState(bool hibernate, bool forceCritical, bool disableWakeEvent);

    /// <summary>Anuluje zaplanowane zamknięcie.</summary>
    public static bool Abort() => Run("/a", throwOnError: false) == 0;

    private static int Run(string args, bool throwOnError)
    {
        var psi = new ProcessStartInfo
        {
            FileName = Path.Combine(Environment.SystemDirectory, "shutdown.exe"),
            Arguments = args,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardError = true,
            RedirectStandardOutput = true,
        };

        using var p = Process.Start(psi) ?? throw new InvalidOperationException(L.Current.ErrorStart);
        string err = p.StandardError.ReadToEnd() + p.StandardOutput.ReadToEnd();
        p.WaitForExit();

        if (throwOnError && p.ExitCode != 0)
            throw new InvalidOperationException($"shutdown.exe {args}\n{L.Current.ErrorCode}: {p.ExitCode}\n{err.Trim()}");

        return p.ExitCode;
    }
}
