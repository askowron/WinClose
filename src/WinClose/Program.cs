namespace WinClose;

internal static class Program
{
    private const int ExitOk = 0, ExitShutdownError = 1, ExitBadArgs = 2;

    [STAThread]
    private static int Main(string[] args)
    {
        ApplicationConfiguration.Initialize();

#if DEBUG
        // Tylko Debug: zrzuty ekranu do dokumentacji (bez planowania czegokolwiek).
        // Tylko Debug: podgląd wygaszacza (okno odliczania w trybie Preview – nic nie jest planowane).
        if (args.Length == 1 && args[0] == "--preview-saver")
        {
            L.Use(Settings.Language);
            var cd = new CountdownForm(PowerAction.Shutdown, DateTime.Now.AddMinutes(42).AddSeconds(30)) { Preview = true };
            cd.Shown += (_, _) => cd.BeginInvoke(() => cd.ShowSaver(onClosed: Application.Exit));
            Application.Run(cd);
            return ExitOk;
        }
        if (args.Length is 2 or 3 && args[0] == "--doc-screenshots")
        {
            DocScreenshots.Run(args[1], args.Length == 3 ? args[2] : "en");
            return ExitOk;
        }
#endif

        var o = CommandLine.Parse(args, out string? error);
        if (o is null)
        {
            CommandLine.Print($"Error: {error}\n\n{CommandLine.Usage}", isError: true);
            return ExitBadArgs;
        }
        if (o.Help)
        {
            CommandLine.Print(CommandLine.Usage);
            return ExitOk;
        }

        // Język: --lang (tylko na to uruchomienie) > zapisany wybór > język systemu.
        L.Use(o.Lang ?? Settings.Language);

        // ── Zdalne sterowanie / usługa ──
        if (o.Service) return RemoteServiceHost.Run();
        if (o.RemoteForeground) return RemoteServiceHost.RunForeground();
        if (o.InstallService) return InstallService();
        if (o.UninstallService) return ServiceOp("--uninstall-service", ServiceManager.Uninstall);
        if (o.StartService) return ServiceOp("--start-service", ServiceManager.Start);
        if (o.StopService) return ServiceOp("--stop-service", ServiceManager.Stop);
        if (o.RotateToken) return RotateToken();
        if (o.RelayConfigured) return ConfigureRelay(o);
        if (o.RelayOff) return ClearRelay();
        if (o.PairingCode)
        {
            CommandLine.Print(RemoteConfig.BuildPayloadForThisComputer(), consoleOnly: true);
            return ExitOk;
        }

        if (o.Background)
        {
            Agent.Run();
            return ExitOk;
        }
        if (o.Automation)
        {
            Application.Run(new AutomationForm { StartPosition = FormStartPosition.CenterScreen });
            return ExitOk;
        }

        if (o.Cancel)
        {
            bool ok = ShutdownService.Abort();
            CommandLine.Print(ok ? "Scheduled shutdown / restart cancelled."
                                 : "Nothing to cancel – no shutdown / restart is scheduled.", consoleOnly: true);
            return ok ? ExitOk : ExitShutdownError;
        }

        var main = new MainForm();

        if (o.IsComplete)
        {
            var action = o.Action!.Value;
            var target = o.Target()!.Value;
            int seconds = (int)Math.Ceiling((target - DateTime.Now).TotalSeconds);
            try
            {
                ShutdownService.Schedule(action, seconds);
            }
            catch (Exception ex)
            {
                CommandLine.Print(ex.Message, isError: true);
                return ExitShutdownError;
            }
            target = DateTime.Now.AddSeconds(seconds);

            CommandLine.Print($"{L.Current.CountdownText(action)}: {target:yyyy-MM-dd HH:mm:ss}", consoleOnly: true);
            if (o.NoWindow) return ExitOk;

            // Bez okna ustawień – od razu okno odliczania; po anulowaniu pojawi się okno główne.
            main.ShowCountdown(action, target);
            Application.Run(new ApplicationContext(main));
            return ExitOk;
        }

        main.Prefill(o);
        Application.Run(main);
        return ExitOk;
    }

    // ── Operacje usługi (wymagają administratora – w razie potrzeby ponowne uruchomienie przez UAC) ──

    private static int InstallService()
    {
        if (ElevateIfNeeded("--install-service")) return ExitOk;
        try { RemoteConfig.GetOrCreateMachineToken(); }
        catch (Exception ex)
        {
            CommandLine.Print($"Could not create the pairing token: {ex.Message}", isError: true);
            return ExitShutdownError;
        }
        var (ok, message) = ServiceManager.Install(Environment.ProcessPath!);
        CommandLine.Print(message, isError: !ok, consoleOnly: ok);
        return ok ? ExitOk : ExitShutdownError;
    }

    private static int ServiceOp(string elevatedArgs, Func<(bool Ok, string Message)> op)
    {
        if (ElevateIfNeeded(elevatedArgs)) return ExitOk;
        var (ok, message) = op();
        CommandLine.Print(message, isError: !ok, consoleOnly: ok);
        return ok ? ExitOk : ExitShutdownError;
    }

    private static int RotateToken()
    {
        bool serviceExists = ServiceManager.QueryState() != ServiceStateKind.NotInstalled;
        if (serviceExists && ElevateIfNeeded("--rotate-token")) return ExitOk;

        try
        {
            string token = serviceExists
                ? RemoteConfig.RotateMachineToken()
                : RemoteConfig.RotateUserToken();
            if (serviceExists) ServiceManager.RestartIfRunning();
            string payload = RemoteConfig.BuildPayload(RemoteConfig.ComputerName, RemoteConfig.GetLanIp(),
                RemoteConfig.Port, token, RemoteConfig.Relay);
            CommandLine.Print(payload, consoleOnly: true);
            return ExitOk;
        }
        catch (Exception ex)
        {
            CommandLine.Print($"Could not rotate the token: {ex.Message}", isError: true);
            return ExitShutdownError;
        }
    }

    private static int ConfigureRelay(CliOptions o)
    {
        string args = $"--relay \"{o.RelayProjectId}\" \"{o.RelayApiKey}\"";
        if (ElevateIfNeeded(args)) return ExitOk;
        try
        {
            var relay = RemoteConfig.SaveRelay(o.RelayProjectId!, o.RelayApiKey!);
            ServiceManager.RestartIfRunning();
            string payload = RemoteConfig.BuildPayloadForThisComputer();
            CommandLine.Print($"Cloud relay enabled (computerId {relay.ComputerId}).\n{payload}", consoleOnly: true);
            return ExitOk;
        }
        catch (Exception ex)
        {
            CommandLine.Print($"Could not configure the relay: {ex.Message}", isError: true);
            return ExitShutdownError;
        }
    }

    private static int ClearRelay()
    {
        if (ElevateIfNeeded("--relay-off")) return ExitOk;
        try
        {
            RemoteConfig.ClearRelay();
            ServiceManager.RestartIfRunning();
            CommandLine.Print("Cloud relay disabled.", consoleOnly: true);
            return ExitOk;
        }
        catch (Exception ex)
        {
            CommandLine.Print($"Could not disable the relay: {ex.Message}", isError: true);
            return ExitShutdownError;
        }
    }

    /// <summary>True, gdy bieżący proces nie ma uprawnień i uruchomiono go podwyższonego (UAC).</summary>
    private static bool ElevateIfNeeded(string arguments) => ServiceManager.ElevateIfNeeded(arguments);
}
