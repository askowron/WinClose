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

    // ── Zdalne sterowanie (telefon / relay) ─────────────────

    /// <summary>Akcja wykonywana zdalnie z WinCloseRemote: uśpij, hibernuj, wyloguj, zamknij.</summary>
    internal enum RemotePowerAction
    {
        Sleep,
        Hibernate,
        Logoff,
        Shutdown,
    }

    public static string RemoteActionName(RemotePowerAction a) => a switch
    {
        RemotePowerAction.Sleep => "sleep",
        RemotePowerAction.Hibernate => "hibernate",
        RemotePowerAction.Logoff => "logoff",
        _ => "shutdown",
    };

    public static bool TryParseRemoteAction(string? s, out RemotePowerAction action)
    {
        switch (s?.Trim().ToLowerInvariant())
        {
            case "sleep" or "suspend" or "standby" or "uspij" or "uśpij":
                action = RemotePowerAction.Sleep; return true;
            case "hibernate" or "hibernuj":
                action = RemotePowerAction.Hibernate; return true;
            case "logoff" or "logout" or "signout" or "sign-out" or "wyloguj":
                action = RemotePowerAction.Logoff; return true;
            case "shutdown" or "poweroff" or "off" or "zamknij":
                action = RemotePowerAction.Shutdown; return true;
            default:
                action = default; return false;
        }
    }

    /// <summary>
    /// Natychmiastowe wykonanie akcji zdalnej. Działa także z procesu usługi (SYSTEM, sesja 0):
    /// wylogowanie przez WTS (aktywna sesja konsoli), uśpienie/hibernacja przez SetSuspendState.
    /// Uwaga: SetSuspendState(hibernate: true) wraca dopiero po wybudzeniu komputera.
    /// </summary>
    public static (bool Ok, string? Error) ExecuteRemote(RemotePowerAction action)
    {
        EnableShutdownPrivilege();
        switch (action)
        {
            case RemotePowerAction.Sleep:
                return SetSuspendState(false, false, false)
                    ? (true, null) : (false, $"SetSuspendState(sleep) failed, error {Marshal.GetLastWin32Error()}");
            case RemotePowerAction.Hibernate:
                return SetSuspendState(true, false, false)
                    ? (true, null) : (false, $"SetSuspendState(hibernate) failed, error {Marshal.GetLastWin32Error()} (hibernation may be disabled: powercfg /hibernate on)");
            case RemotePowerAction.Logoff:
                if (LogoffActiveConsoleSession()) return (true, null);
                return Run("/l /f", throwOnError: false) == 0
                    ? (true, null) : (false, "Logoff failed (WTSLogoffUser and shutdown /l both failed)");
            default:
                return Run("/s /f /t 0 /d p:0:0", throwOnError: false) == 0
                    ? (true, null) : (false, "shutdown /s failed");
        }
    }

    /// <summary>Wylogowanie aktywnej sesji konsoli przez WTS – działa z usługi w sesji 0.</summary>
    private static bool LogoffActiveConsoleSession()
    {
        IntPtr server = WTSOpenServer(null);
        if (server == IntPtr.Zero) return false;
        try
        {
            uint sessionId = WTSGetActiveConsoleSessionId();
            if (sessionId == 0xFFFFFFFF) return false;
            return WTSLogoffUser(server, sessionId, false);
        }
        finally { WTSCloseServer(server); }
    }

    [DllImport("wtsapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern IntPtr WTSOpenServer([MarshalAs(UnmanagedType.LPWStr)] string? machineName);

    [DllImport("wtsapi32.dll")]
    private static extern void WTSCloseServer(IntPtr serverHandle);

    [DllImport("wtsapi32.dll", SetLastError = true)]
    private static extern bool WTSLogoffUser(IntPtr serverHandle, uint sessionId, bool bWait);

    [DllImport("wtsapi32.dll")]
    private static extern uint WTSGetActiveConsoleSessionId();

    /// <summary>Włącza SeShutdownPrivilege dla bieżącego procesu (uśpienie, wylogowanie, zamknięcie z usługi).</summary>
    private static void EnableShutdownPrivilege()
    {
        try
        {
            const uint TOKEN_ADJUST_PRIVILEGES = 0x0020, TOKEN_QUERY = 0x0008;
            if (!OpenProcessToken(GetCurrentProcess(), TOKEN_ADJUST_PRIVILEGES | TOKEN_QUERY, out IntPtr token))
                return;
            try
            {
                var luid = new LUID();
                if (!LookupPrivilegeValue(null, "SeShutdownPrivilege", ref luid)) return;
                var tp = new TOKEN_PRIVILEGES
                {
                    PrivilegeCount = 1,
                    Privileges = new LUID_AND_ATTRIBUTES { Luid = luid, Attributes = 0x02 /*SE_PRIVILEGE_ENABLED*/ },
                };
                AdjustTokenPrivileges(token, false, ref tp, 0, IntPtr.Zero, IntPtr.Zero);
            }
            finally { CloseHandle(token); }
        }
        catch { /* brak uprawnienia – akcja i tak zostanie podjęta */ }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct LUID { public uint LowPart; public int HighPart; }

    [StructLayout(LayoutKind.Sequential)]
    private struct LUID_AND_ATTRIBUTES { public LUID Luid; public uint Attributes; }

    [StructLayout(LayoutKind.Sequential)]
    private struct TOKEN_PRIVILEGES
    {
        public uint PrivilegeCount;
        public LUID_AND_ATTRIBUTES Privileges;
    }

    [DllImport("advapi32.dll", SetLastError = true)]
    private static extern bool OpenProcessToken(IntPtr processHandle, uint desiredAccess, out IntPtr tokenHandle);

    [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool LookupPrivilegeValue(string? systemName, string name, ref LUID luid);

    [DllImport("advapi32.dll", SetLastError = true)]
    private static extern bool AdjustTokenPrivileges(IntPtr tokenHandle, bool disableAllPrivileges,
        ref TOKEN_PRIVILEGES newState, uint bufferLength, IntPtr previousState, IntPtr returnLength);

    [DllImport("kernel32.dll")]
    private static extern IntPtr GetCurrentProcess();

    [DllImport("kernel32.dll")]
    private static extern bool CloseHandle(IntPtr handle);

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
