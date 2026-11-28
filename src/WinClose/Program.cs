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
}
