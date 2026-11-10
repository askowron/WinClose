using System.Diagnostics;

namespace WinClose;

/// <summary>Akcja systemowa wykonywana o zadanym czasie.</summary>
internal enum PowerAction
{
    Shutdown,
    Restart,
    Logoff,
}

internal static class PowerActionExt
{
    public static string Glyph(this PowerAction a) => a switch
    {
        PowerAction.Restart => Theme.GlyphRestart,
        PowerAction.Logoff => Theme.GlyphSignOut,
        _ => Theme.GlyphPower,
    };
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
    /// Wylogowanie (/l) nie obsługuje /t – jest wykonywane przez aplikację w chwili upływu czasu.
    /// </summary>
    public static void Schedule(PowerAction action, int seconds)
    {
        if (seconds < 0) seconds = 0;
        if (seconds > MaxSeconds) seconds = MaxSeconds;

        // Usuń ewentualne wcześniej zaplanowane zamknięcie (inaczej shutdown zwraca błąd 1190).
        Run("/a", throwOnError: false);

        if (action == PowerAction.Logoff) return;

        string sw = action == PowerAction.Restart ? "/r" : "/s";
        Run($"{sw} /f /t {seconds} /d p:0:0 /c \"{L.Current.CommentText(action)}\"", throwOnError: true);
    }

    /// <summary>Natychmiastowe, wymuszone wykonanie akcji (wylogowanie lub zabezpieczenie po upływie czasu).</summary>
    public static void ExecuteNow(PowerAction action) => Run(action switch
    {
        PowerAction.Restart => "/r /f /t 0",
        PowerAction.Logoff => "/l /f",
        _ => "/s /f /t 0",
    }, throwOnError: false);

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
