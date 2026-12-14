using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.Principal;

namespace WinClose;

internal enum ServiceStateKind
{
    NotInstalled,
    Stopped,
    Running,
    Unknown,
}

/// <summary>
/// Instalacja / odinstalowanie i sterowanie usługą WinCloseRemote przez sc.exe
/// (brak dodatkowych pakietów NuGet). Wymaga uprawnień administratora.
/// </summary>
internal static class ServiceManager
{
    private static string ScPath => Path.Combine(Environment.SystemDirectory, "sc.exe");

    public static bool IsAdministrator()
    {
        using var identity = WindowsIdentity.GetCurrent();
        return new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
    }

    /// <summary>Stan usługi z sc query; kod wyjścia != 0 oznacza brak usługi.</summary>
    public static ServiceStateKind QueryState()
    {
        var (exit, output) = RunSc($"query {RemoteConfig.ServiceName}");
        if (exit != 0) return ServiceStateKind.NotInstalled;
        if (output.Contains("4  RUNNING", StringComparison.OrdinalIgnoreCase) ||
            output.Contains("RUNNING", StringComparison.OrdinalIgnoreCase))
            return ServiceStateKind.Running;
        if (output.Contains("1  STOPPED", StringComparison.OrdinalIgnoreCase) ||
            output.Contains("STOPPED", StringComparison.OrdinalIgnoreCase))
            return ServiceStateKind.Stopped;
        return ServiceStateKind.Unknown;
    }

    /// <summary>Tworzy usługę (binPath = ten exe z --remote-service, start automatyczny), ustawia reakcję na awarię i uruchamia ją.</summary>
    public static (bool Ok, string Message) Install(string exePath)
    {
        // binPath= "\"<exe>" --remote-service" – sc.exe oczekuje ścieżki w cudzysłowach z argumentem;
        // poprawne także dla ścieżek ze spacjami (np. Program Files).
        string binPath = $"\"\\\"{exePath}\\\" --remote-service\"";
        var (exit, output) = RunSc(
            $"create {RemoteConfig.ServiceName} binPath= {binPath} start= auto type= own DisplayName= \"{RemoteConfig.ServiceDisplayName}\"");
        if (exit != 0) return (false, Describe(exit, output));

        RunSc($"failure {RemoteConfig.ServiceName} reset= 86400 actions= restart/5000/restart/5000/restart/5000");
        RunSc($"description {RemoteConfig.ServiceName} \"WinClose remote control (LAN/Firebase relay) for WinCloseRemote\"");

        var (startExit, startOutput) = RunSc($"start {RemoteConfig.ServiceName}");
        return startExit == 0
            ? (true, "Service installed and started.")
            : (true, $"Service installed (start returned {startExit}: {Trim(startOutput)}). It will start with Windows.");
    }

    public static (bool Ok, string Message) Uninstall()
    {
        RunSc($"stop {RemoteConfig.ServiceName}"); // błąd ignorujemy (usługa mogła być zatrzymana)
        var (exit, output) = RunSc($"delete {RemoteConfig.ServiceName}");
        return exit == 0 ? (true, "Service uninstalled.") : (false, Describe(exit, output));
    }

    public static (bool Ok, string Message) Start()
    {
        var (exit, output) = RunSc($"start {RemoteConfig.ServiceName}");
        return exit == 0 ? (true, "Service started.") : (false, Describe(exit, output));
    }

    public static (bool Ok, string Message) Stop()
    {
        var (exit, output) = RunSc($"stop {RemoteConfig.ServiceName}");
        return exit == 0 ? (true, "Service stopped.") : (false, Describe(exit, output));
    }

    /// <summary>Restart, gdy usługa działa (np. po rotacji tokenu).</summary>
    public static void RestartIfRunning()
    {
        if (QueryState() != ServiceStateKind.Running) return;
        Stop();
        Thread.Sleep(600);
        Start();
    }

    /// <summary>Ponowne uruchomienie bieżącego exe z uprawnieniami administratora (monit UAC).</summary>
    public static bool RelaunchElevated(string arguments)
    {
        try
        {
            Process.Start(new ProcessStartInfo(Environment.ProcessPath!, arguments)
            {
                UseShellExecute = true,
                Verb = "runas",
            });
            return true;
        }
        catch (Win32Exception)
        {
            return false; // użytkownik anulował UAC (1223) lub brak uprawnień
        }
        catch { return false; }
    }

    /// <summary>
    /// Gdy bieżący proces nie ma uprawnień administratora, uruchamia go podwyższonego z tym samym
    /// argumentem i zwraca true (wywołujący powinien zakończyć działanie bez dalszych operacji).
    /// </summary>
    public static bool ElevateIfNeeded(string arguments)
    {
        if (IsAdministrator()) return false;
        return RelaunchElevated(arguments);
    }

    private static (int Exit, string Output) RunSc(string arguments)
    {
        var psi = new ProcessStartInfo
        {
            FileName = ScPath,
            Arguments = arguments,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardError = true,
            RedirectStandardOutput = true,
        };
        using var p = Process.Start(psi)!;
        string output = p.StandardOutput.ReadToEnd() + p.StandardError.ReadToEnd();
        p.WaitForExit();
        return (p.ExitCode, output);
    }

    private static string Describe(int exit, string output) => exit switch
    {
        5 => $"Access denied (error 5). Run WinClose elevated (administrator).\n{Trim(output)}",
        1060 => "Service is not installed.",
        1062 => "Service has not been started.",
        1056 => "Service is already running.",
        _ => $"sc.exe failed with code {exit}.\n{Trim(output)}",
    };

    private static string Trim(string s) => s.Trim();
}

/// <summary>
/// Host usługi Windows bez pakietu hostingowego: rejestruje procedurę w SCM
/// (StartServiceCtrlDispatcher), obsługuje STOP/SHUTDOWN i wystawia RemoteHost + relay.
///
/// Uruchomienie spoza SCM (ręczne --remote-service / --remote-host) działa jako proces
/// działający na pierwszym planie – do testów bez instalacji usługi.
/// </summary>
internal static class RemoteServiceHost
{
    private const uint SERVICE_STOPPED = 1, SERVICE_START_PENDING = 2, SERVICE_STOP_PENDING = 3, SERVICE_RUNNING = 4;
    private const uint SERVICE_ACCEPT_STOP = 0x00000001, SERVICE_ACCEPT_SHUTDOWN = 0x00000004;
    private const uint SERVICE_CONTROL_STOP = 1, SERVICE_CONTROL_INTERROGATE = 4, SERVICE_CONTROL_SHUTDOWN = 5;

    private static readonly ManualResetEventSlim StopEvent = new(false);
    private static IntPtr _statusHandle;
    private static uint _currentState = SERVICE_STOPPED;
    private static RemoteHost? _host;
    private static FirebaseRelayPoller? _relay;

    // Delegaty muszą żyć tak długo, jak usługa – trzymane w polach statycznych.
    private static readonly ServiceMainProc MainProc = ServiceMain;
    private static readonly CtrlHandlerExProc CtrlHandler = HandlerEx;

    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate void ServiceMainProc(uint argc, IntPtr argv);

    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate uint CtrlHandlerExProc(uint control, uint eventType, IntPtr eventData, IntPtr context);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct SERVICE_STATUS
    {
        public uint dwServiceType;
        public uint dwServiceState;
        public uint dwControlsAccepted;
        public uint dwWin32ExitCode;
        public uint dwServiceSpecificExitCode;
        public uint dwCheckPoint;
        public uint dwWaitHint;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct SERVICE_TABLE_ENTRY
    {
        [MarshalAs(UnmanagedType.LPWStr)] public string? lpServiceName;
        public IntPtr lpServiceProc;
    }

    [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool StartServiceCtrlDispatcher([In] SERVICE_TABLE_ENTRY[] lpServiceStartTable);

    [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern IntPtr RegisterServiceCtrlHandlerEx(string lpServiceName, CtrlHandlerExProc lpHandlerProc, IntPtr lpContext);

    [DllImport("advapi32.dll", SetLastError = true)]
    private static extern bool SetServiceStatus(IntPtr hServiceStatus, ref SERVICE_STATUS lpServiceStatus);

    /// <summary>Punkt wejścia trybu usługi (WinClose.exe --remote-service). Blokuje do zatrzymania.</summary>
    public static int Run()
    {
        var table = new[]
        {
            new SERVICE_TABLE_ENTRY
            {
                lpServiceName = RemoteConfig.ServiceName,
                lpServiceProc = Marshal.GetFunctionPointerForDelegate(MainProc),
            },
            new SERVICE_TABLE_ENTRY { lpServiceName = null, lpServiceProc = IntPtr.Zero },
        };

        if (StartServiceCtrlDispatcher(table))
            return 0;

        // Nie uruchomiono przez SCM (ręczne uruchomienie) – tryb pierwszego planu do testów.
        return RunForeground();
    }

    /// <summary>Serwer w pierwszym planie (testy bez usługi; kończymy Ctrl+C).</summary>
    public static int RunForeground()
    {
        StopEvent.Reset();
        string token = RemoteConfig.MachineToken ?? RemoteConfig.GetOrCreateUserToken();
        try
        {
            _host = new RemoteHost(RemoteConfig.Port, token, RemoteConfig.ComputerName);
            _host.Start();
        }
        catch (Exception ex)
        {
            CommandLine.Print($"Remote host failed to start: {ex.Message}", isError: true);
            return 1;
        }

        EnsureRelayComputerId();
        if (RemoteConfig.Relay is RelayConfig relay)
        {
            _relay = new FirebaseRelayPoller(relay, token);
            _relay.Start();
        }

        using var cancelled = new ManualResetEventSlim(false);
        Console.CancelKeyPress += (_, e) => { e.Cancel = true; cancelled.Set(); };
        CommandLine.Print(
            $"WinCloseRemote host listening on port {RemoteConfig.Port} ({RemoteConfig.ComputerName}). Press Ctrl+C to stop.",
            consoleOnly: true);
        cancelled.Wait();
        StopAll();
        return 0;
    }

    /// <summary>Przy pierwszym starcie usługi nadaje komputerowi identyfikator relayu (bez pytania użytkownika o klucze).</summary>
    private static void EnsureRelayComputerId()
    {
        try { RemoteConfig.GetOrCreateRelayComputerId(); }
        catch { /* brak uprawnień (tryb foreground) – relay ruszy, gdy ID istnieje */ }
    }

    private static void ServiceMain(uint argc, IntPtr argv)
    {
        _statusHandle = RegisterServiceCtrlHandlerEx(RemoteConfig.ServiceName, CtrlHandler, IntPtr.Zero);
        if (_statusHandle == IntPtr.Zero) return;

        SetState(SERVICE_START_PENDING, 0);
        try
        {
            string token = RemoteConfig.GetOrCreateMachineToken();
            _host = new RemoteHost(RemoteConfig.Port, token, RemoteConfig.ComputerName);
            _host.Start();
            EnsureRelayComputerId();
            if (RemoteConfig.Relay is RelayConfig relay)
            {
                _relay = new FirebaseRelayPoller(relay, token);
                _relay.Start();
            }
        }
        catch
        {
            SetState(SERVICE_STOPPED, 0);
            return;
        }

        SetState(SERVICE_RUNNING, SERVICE_ACCEPT_STOP | SERVICE_ACCEPT_SHUTDOWN);
        StopEvent.Wait();
        StopAll();
        SetState(SERVICE_STOPPED, 0);
    }

    private static uint HandlerEx(uint control, uint eventType, IntPtr eventData, IntPtr context)
    {
        switch (control)
        {
            case SERVICE_CONTROL_STOP:
            case SERVICE_CONTROL_SHUTDOWN:
                SetState(SERVICE_STOP_PENDING, SERVICE_ACCEPT_STOP | SERVICE_ACCEPT_SHUTDOWN);
                StopEvent.Set();
                break;
            case SERVICE_CONTROL_INTERROGATE:
                SetState(_currentState, SERVICE_ACCEPT_STOP | SERVICE_ACCEPT_SHUTDOWN);
                break;
        }
        return 0; // NO_ERROR
    }

    private static void SetState(uint state, uint controlsAccepted)
    {
        _currentState = state;
        var status = new SERVICE_STATUS
        {
            dwServiceType = 0x00000010, // SERVICE_WIN32_OWN_PROCESS
            dwServiceState = state,
            dwControlsAccepted = controlsAccepted,
            dwWin32ExitCode = 0,
            dwServiceSpecificExitCode = 0,
            dwCheckPoint = 0,
            dwWaitHint = 0,
        };
        if (_statusHandle != IntPtr.Zero)
            SetServiceStatus(_statusHandle, ref status);
    }

    private static void StopAll()
    {
        try { _relay?.Dispose(); } catch { /* ignoruj */ }
        try { _host?.Dispose(); } catch { /* ignoruj */ }
        _relay = null;
        _host = null;
    }
}
