using System.Globalization;

namespace WinClose;

/// <summary>
/// Zestaw tekstów interfejsu dla jednego języka.
/// Tablice indeksowane wartością <see cref="PowerAction"/>: [Shutdown, Restart, Logoff, Sleep].
/// </summary>
internal sealed class Lang
{
    public required string Code { get; init; }
    public required string Name { get; init; }

    public required string Subtitle { get; init; }
    public required string[] Actions { get; init; }     // przełącznik akcji (krótko)
    public required string[] Titles { get; init; }      // tytuł okna głównego
    public required string[] Schedule { get; init; }    // przycisk „Zaplanuj …”
    public required string[] Countdown { get; init; }   // nagłówek okna odliczania
    public required string[] Confirm { get; init; }     // „Anulować …?”
    public required string[] Comment { get; init; }     // komentarz dla shutdown.exe /c
    public required string[] Modes { get; init; }       // [o godzinie, za określony czas]

    public required string UnitHour { get; init; }      // pod pokrętłem – tryb „o godzinie”
    public required string UnitMinute { get; init; }
    public required string UnitHours { get; init; }     // pod pokrętłem – tryb „za czas”
    public required string UnitMinutes { get; init; }
    public required string D { get; init; }             // skróty jednostek
    public required string H { get; init; }
    public required string Min { get; init; }

    public required string InFormat { get; init; }      // „za {0}”
    public required string Today { get; init; }
    public required string Tomorrow { get; init; }
    public required string Warning { get; init; }
    public required string SetTime { get; init; }
    public required string TimeMustBePositive { get; init; }

    public required string StatusNormal { get; init; }
    public required string Cancel { get; init; }
    public required string Yes { get; init; }
    public required string No { get; init; }

    public required string ErrorTitle { get; init; }
    public required string ErrorStart { get; init; }
    public required string ErrorCode { get; init; }
    public required string SystemLanguage { get; init; } // pozycja „język systemu” na liście

    // ── Automatyzacja ──
    public required string Automation { get; init; }
    public required string AutomationOff { get; init; }
    public required string RecurringFmt { get; init; }
    public required string IdleFmt { get; init; }
    public required string RecurringTitle { get; init; }
    public required string NoRecurring { get; init; }
    public required string Add { get; init; }
    public required string Remove { get; init; }
    public required string IdleTitle { get; init; }
    public required string IdleAfter { get; init; }
    public required string IdleWarning { get; init; }
    public required string WarnBefore { get; init; }
    public required string Save { get; init; }
    public required string BackgroundNote { get; init; }
    public required string TrayOpen { get; init; }
    public required string TrayAutomation { get; init; }
    public required string TrayExit { get; init; }
    public required string IdleStatus { get; init; }
    public required string Sec { get; init; }

    // ── Wygaszacz ──
    public required string Saver { get; init; }      // nazwa opcji
    public required string SaverSub { get; init; }   // opis pod nazwą
    public required string SaverMinutesTip { get; init; } // podpowiedź pola minut (0 = od razu)
    public required string SaverHint { get; init; }  // na ekranie wygaszacza

    // ── Uśpienie ──
    public required string SleepNote { get; init; }   // zamiast ostrzeżenia w oknie głównym
    public required string SleepStatus { get; init; } // stan w oknie odliczania

    // ── Zdalne sterowanie (usługa + WinCloseRemote) ──
    public required string Remote { get; init; }
    public required string RemoteSub { get; init; }
    public required string SvcNotInstalled { get; init; }
    public required string SvcStopped { get; init; }
    public required string SvcRunning { get; init; }
    public required string SvcUnknown { get; init; }
    public required string InstallService { get; init; }
    public required string UninstallService { get; init; }
    public required string StartService { get; init; }
    public required string StopService { get; init; }
    public required string PairHint { get; init; }
    public required string NewPairCode { get; init; }
    public required string RelayOn { get; init; }
    public required string RelayOff { get; init; }
    public required string AdminHint { get; init; }
    public required string RemoteNote { get; init; }
    public required string Address { get; init; }
    public required string Close { get; init; }

    public CultureInfo Culture => CultureInfo.GetCultureInfo(Code);

    public string Action(PowerAction a) => Actions[(int)a];
    public string Title(PowerAction a) => Titles[(int)a];
    public string ScheduleText(PowerAction a) => Schedule[(int)a];
    public string CountdownText(PowerAction a) => Countdown[(int)a];
    public string ConfirmText(PowerAction a) => Confirm[(int)a];
    public string CommentText(PowerAction a) => Comment[(int)a];

    public string Hours(int n) => $"{n} {H}";
    public string Minutes(int n) => $"{n} {Min}";

    public string DayName(DateTime t) =>
        t.Date == DateTime.Today ? Today :
        t.Date == DateTime.Today.AddDays(1) ? Tomorrow :
        t.ToString("d", Culture);

    /// <summary>Czas trwania, np. „1 h 5 min”.</summary>
    public string Duration(TimeSpan span)
    {
        int total = (int)Math.Ceiling(span.TotalMinutes);
        int h = total / 60, m = total % 60;
        if (h >= 24) return $"{h / 24} {D} {h % 24} {H} {m} {Min}";
        if (h > 0) return m > 0 ? $"{h} {H} {m} {Min}" : $"{h} {H}";
        return $"{m} {Min}";
    }

    public string In(TimeSpan span) => string.Format(InFormat, Duration(span));

    public string Seconds(int n) => $"{n} {Sec}";

    /// <summary>Krótki opis stanu automatyzacji, np. „Automation: 2 recurring · idle sign-out after 30 min”.</summary>
    public string AutomationSummary(AutomationSettings a)
    {
        var parts = new List<string>();
        int n = a.Recurring.Count(r => r.Enabled && r.Days != 0);
        if (n > 0) parts.Add(string.Format(RecurringFmt, n));
        if (a.IdleLogoff) parts.Add(string.Format(IdleFmt, Minutes(a.IdleMinutes)));
        return parts.Count == 0 ? AutomationOff : $"{Automation}: {string.Join(" · ", parts)}";
    }
}

/// <summary>Bieżący język aplikacji.</summary>
internal static class L
{
    /// <summary>Język wynikający z ustawień systemu (fallback: angielski).</summary>
    public static Lang System { get; } = Find(CultureInfo.CurrentUICulture.Name) ?? Languages.English;

    public static Lang Current { get; private set; } = System;

    /// <summary>true = język wybrany ręcznie, false = wg systemu.</summary>
    public static bool IsOverridden { get; private set; }

    public static IReadOnlyList<Lang> All => Languages.All;

    /// <summary>Ustawia język wg kodu (np. „de”, „pt-BR”); pusty/nieznany kod → język systemu.</summary>
    public static void Use(string? code)
    {
        var lang = Find(code);
        IsOverridden = lang is not null;
        Current = lang ?? System;
    }

    public static Lang? Find(string? code)
    {
        if (string.IsNullOrWhiteSpace(code)) return null;
        // dopasowanie po języku nadrzędnym: „pl-PL” → „pl”, „zh-Hans-CN” → „zh”
        string two = code.Split('-', '_')[0].ToLowerInvariant();
        return Languages.All.FirstOrDefault(l => l.Code.StartsWith(two + "-", StringComparison.OrdinalIgnoreCase));
    }
}

internal static class Languages
{
    public static readonly Lang English = new()
    {
        Code = "en-US", Name = "English",
        Subtitle = "Forced system action at a set time",
        Actions = ["Shut down", "Restart", "Sign out", "Sleep"],
        Titles = ["System shutdown", "Restart", "Sign out", "Sleep"],
        Schedule = ["Schedule shutdown", "Schedule restart", "Schedule sign-out", "Schedule sleep"],
        Countdown = ["Shutdown", "Restart", "Sign-out", "Sleep"],
        Confirm = ["Cancel shutdown?", "Cancel restart?", "Cancel sign-out?", "Cancel sleep?"],
        Comment = ["WinClose: scheduled shutdown", "WinClose: scheduled restart", "WinClose: scheduled sign-out", "WinClose: scheduled sleep"],
        Modes = ["At a time", "After a delay"],
        UnitHour = "hour", UnitMinute = "minute", UnitHours = "hours", UnitMinutes = "minutes",
        D = "d", H = "h", Min = "min",
        InFormat = "in {0}", Today = "Today", Tomorrow = "Tomorrow",
        Warning = "Open apps will be closed without saving.",
        SetTime = "Set the time", TimeMustBePositive = "Time must be longer than 0 minutes",
        StatusNormal = "Apps will be closed",
        Cancel = "Cancel", Yes = "Yes", No = "No",
        ErrorTitle = "Shutdown error", ErrorStart = "Could not start shutdown.exe", ErrorCode = "Error code",
        SystemLanguage = "System default",
        Automation = "Automation", AutomationOff = "Automation: off",
        RecurringFmt = "{0} recurring", IdleFmt = "idle sign-out after {0}",
        RecurringTitle = "Recurring actions", NoRecurring = "No recurring actions. Click Add to create one.",
        Add = "Add", Remove = "Remove",
        IdleTitle = "Sign out when idle", IdleAfter = "Inactivity",
        IdleWarning = "Warning", WarnBefore = "Warn",
        Save = "Save", BackgroundNote = "When automation is on, WinClose runs in the notification area and starts with Windows.",
        TrayOpen = "Open WinClose", TrayAutomation = "Automation…",
        TrayExit = "Exit", IdleStatus = "No activity – signing out",
        Sec = "s",
        Saver = "Digital rain screen saver", SaverSub = "When idle during the countdown", SaverMinutesTip = "Minutes of inactivity (0 = right when the countdown starts)",
        SaverHint = "Click ✕ or press Esc to return",
        SleepNote = "Open apps stay open while the computer sleeps.", SleepStatus = "Apps will stay open",
        Remote = "Remote control", RemoteSub = "Windows service + phone pairing (WinCloseRemote)",
        SvcNotInstalled = "Service: not installed", SvcStopped = "Service: installed, stopped",
        SvcRunning = "Service: running", SvcUnknown = "Service: unknown state",
        InstallService = "Install service", UninstallService = "Uninstall service",
        StartService = "Start service", StopService = "Stop service",
        PairHint = "Scan this QR code with WinCloseRemote to add this computer.",
        NewPairCode = "New pairing code",
        RelayOn = "Cloud relay: on", RelayOff = "Cloud relay: off (LAN only)",
        AdminHint = "Installing/uninstalling needs administrator rights (UAC prompt).",
        RemoteNote = "Anyone with this QR code can control this PC on your network. Keep it private.",
        Address = "Address", Close = "Close",
    };

    public static readonly Lang Polish = new()
    {
        Code = "pl-PL", Name = "Polski",
        Subtitle = "Wymuszona akcja systemu o zadanym czasie",
        Actions = ["Wyłącz", "Restart", "Wyloguj", "Uśpij"],
        Titles = ["Wyłączenie systemu", "Ponowne uruchomienie", "Wylogowanie", "Uśpienie"],
        Schedule = ["Zaplanuj wyłączenie", "Zaplanuj ponowne uruchomienie", "Zaplanuj wylogowanie", "Zaplanuj uśpienie"],
        Countdown = ["Wyłączenie", "Restart", "Wylogowanie", "Uśpienie"],
        Confirm = ["Anulować wyłączenie?", "Anulować restart?", "Anulować wylogowanie?", "Anulować uśpienie?"],
        Comment = ["WinClose: zaplanowane wyłączenie systemu", "WinClose: zaplanowane ponowne uruchomienie systemu", "WinClose: zaplanowane wylogowanie", "WinClose: zaplanowane uśpienie"],
        Modes = ["O godzinie", "Za określony czas"],
        UnitHour = "godzina", UnitMinute = "minuta", UnitHours = "godzin", UnitMinutes = "minut",
        D = "d", H = "godz.", Min = "min",
        InFormat = "za {0}", Today = "Dziś", Tomorrow = "Jutro",
        Warning = "Otwarte aplikacje zostaną zamknięte bez zapisywania.",
        SetTime = "Ustaw czas", TimeMustBePositive = "Czas musi być dłuższy niż 0 minut",
        StatusNormal = "Aplikacje zostaną zamknięte",
        Cancel = "Anuluj", Yes = "Tak", No = "Nie",
        ErrorTitle = "Błąd shutdown", ErrorStart = "Nie udało się uruchomić shutdown.exe", ErrorCode = "Kod błędu",
        SystemLanguage = "Systemowy",
        Automation = "Automatyzacja", AutomationOff = "Automatyzacja: wył.",
        RecurringFmt = "cykliczne: {0}", IdleFmt = "wylogowanie po {0} bezczynności",
        RecurringTitle = "Akcje cykliczne", NoRecurring = "Brak akcji cyklicznych. Kliknij Dodaj, aby utworzyć.",
        Add = "Dodaj", Remove = "Usuń",
        IdleTitle = "Wyloguj po bezczynności", IdleAfter = "Bezczynność",
        IdleWarning = "Ostrzeżenie", WarnBefore = "Ostrzeż",
        Save = "Zapisz", BackgroundNote = "Gdy automatyzacja jest włączona, WinClose działa w obszarze powiadomień i uruchamia się z Windows.",
        TrayOpen = "Otwórz WinClose", TrayAutomation = "Automatyzacja…",
        TrayExit = "Zakończ", IdleStatus = "Brak aktywności – wylogowanie",
        Sec = "s",
        Saver = "Wygaszacz „cyfrowy deszcz”", SaverSub = "Przy bezczynności podczas odliczania", SaverMinutesTip = "Minuty bezczynności (0 = od razu po rozpoczęciu odliczania)",
        SaverHint = "Kliknij ✕ lub naciśnij Esc, aby wrócić",
        SleepNote = "Otwarte aplikacje pozostaną otwarte.", SleepStatus = "Aplikacje pozostaną otwarte",
        Remote = "Zdalne sterowanie", RemoteSub = "Usługa Windows + parowanie telefonu (WinCloseRemote)",
        SvcNotInstalled = "Usługa: niezainstalowana", SvcStopped = "Usługa: zainstalowana, zatrzymana",
        SvcRunning = "Usługa: działa", SvcUnknown = "Usługa: nieznany stan",
        InstallService = "Zainstaluj usługę", UninstallService = "Odinstaluj usługę",
        StartService = "Uruchom usługę", StopService = "Zatrzymaj usługę",
        PairHint = "Zeskanuj ten kod QR w WinCloseRemote, aby dodać ten komputer.",
        NewPairCode = "Nowy kod parowania",
        RelayOn = "Relay w chmurze: włączony", RelayOff = "Relay w chmurze: wyłączony (tylko LAN)",
        AdminHint = "Instalacja/odinstalowanie wymaga uprawnień administratora (monit UAC).",
        RemoteNote = "Każdy, kto ma ten kod QR, może sterować tym komputerem w sieci. Nie udostępniaj kodu.",
        Address = "Adres", Close = "Zamknij",
    };

    public static readonly Lang German = new()
    {
        Code = "de-DE", Name = "Deutsch",
        Subtitle = "Erzwungene Aktion zur festgelegten Zeit",
        Actions = ["Ausschalten", "Neu starten", "Abmelden", "Standby"],
        Titles = ["Herunterfahren", "Neustart", "Abmelden", "Energie sparen"],
        Schedule = ["Herunterfahren planen", "Neustart planen", "Abmeldung planen", "Energie sparen planen"],
        Countdown = ["Herunterfahren", "Neustart", "Abmeldung", "Energie sparen"],
        Confirm = ["Herunterfahren abbrechen?", "Neustart abbrechen?", "Abmeldung abbrechen?", "Energie sparen abbrechen?"],
        Comment = ["WinClose: geplantes Herunterfahren", "WinClose: geplanter Neustart", "WinClose: geplante Abmeldung", "WinClose: geplantes Energiesparen"],
        Modes = ["Um Uhrzeit", "Nach Dauer"],
        UnitHour = "Stunde", UnitMinute = "Minute", UnitHours = "Stunden", UnitMinutes = "Minuten",
        D = "T", H = "Std.", Min = "Min.",
        InFormat = "in {0}", Today = "Heute", Tomorrow = "Morgen",
        Warning = "Offene Apps werden ohne Speichern geschlossen.",
        SetTime = "Zeit einstellen", TimeMustBePositive = "Die Zeit muss größer als 0 Minuten sein",
        StatusNormal = "Apps werden geschlossen",
        Cancel = "Abbrechen", Yes = "Ja", No = "Nein",
        ErrorTitle = "Fehler beim Herunterfahren", ErrorStart = "shutdown.exe konnte nicht gestartet werden", ErrorCode = "Fehlercode",
        SystemLanguage = "Systemsprache",
        Automation = "Automatisierung", AutomationOff = "Automatisierung: aus",
        RecurringFmt = "{0} wiederkehrend", IdleFmt = "Abmelden nach {0} Inaktivität",
        RecurringTitle = "Wiederkehrende Aktionen", NoRecurring = "Keine wiederkehrenden Aktionen. Klicken Sie auf Hinzufügen.",
        Add = "Hinzufügen", Remove = "Entfernen",
        IdleTitle = "Bei Inaktivität abmelden", IdleAfter = "Inaktivität",
        IdleWarning = "Warnung", WarnBefore = "Warnen",
        Save = "Speichern", BackgroundNote = "Bei aktiver Automatisierung läuft WinClose im Infobereich und startet mit Windows.",
        TrayOpen = "WinClose öffnen", TrayAutomation = "Automatisierung…",
        TrayExit = "Beenden", IdleStatus = "Keine Aktivität – Abmeldung",
        Sec = "s",
        Saver = "Bildschirmschoner „Code-Regen“", SaverSub = "Bei Inaktivität im Countdown", SaverMinutesTip = "Minuten Inaktivität (0 = sofort beim Start des Countdowns)",
        SaverHint = "✕ klicken oder Esc drücken, um zurückzukehren",
        SleepNote = "Offene Apps bleiben im Energiesparmodus geöffnet.", SleepStatus = "Apps bleiben geöffnet",
        Remote = "Fernsteuerung", RemoteSub = "Windows-Dienst + Handy-Kopplung (WinCloseRemote)",
        SvcNotInstalled = "Dienst: nicht installiert", SvcStopped = "Dienst: installiert, gestoppt",
        SvcRunning = "Dienst: läuft", SvcUnknown = "Dienst: unbekannter Zustand",
        InstallService = "Dienst installieren", UninstallService = "Dienst deinstallieren",
        StartService = "Dienst starten", StopService = "Dienst stoppen",
        PairHint = "Scannen Sie diesen QR-Code mit WinCloseRemote, um diesen Computer hinzuzufügen.",
        NewPairCode = "Neuer Kopplungscode",
        RelayOn = "Cloud-Relay: ein", RelayOff = "Cloud-Relay: aus (nur LAN)",
        AdminHint = "Installation/Deinstallation erfordert Administratorrechte (UAC).",
        RemoteNote = "Jeder mit diesem QR-Code kann diesen PC im Netzwerk steuern. Halten Sie ihn geheim.",
        Address = "Adresse", Close = "Schließen",
    };

    public static readonly Lang French = new()
    {
        Code = "fr-FR", Name = "Français",
        Subtitle = "Action système forcée à l'heure choisie",
        Actions = ["Arrêter", "Redémarrer", "Déconnecter", "Veille"],
        Titles = ["Arrêt du système", "Redémarrage", "Déconnexion", "Mise en veille"],
        Schedule = ["Planifier l'arrêt", "Planifier le redémarrage", "Planifier la déconnexion", "Planifier la mise en veille"],
        Countdown = ["Arrêt", "Redémarrage", "Déconnexion", "Mise en veille"],
        Confirm = ["Annuler l'arrêt ?", "Annuler le redémarrage ?", "Annuler la déconnexion ?", "Annuler la mise en veille ?"],
        Comment = ["WinClose : arrêt planifié", "WinClose : redémarrage planifié", "WinClose : déconnexion planifiée", "WinClose : mise en veille planifiée"],
        Modes = ["À une heure", "Après un délai"],
        UnitHour = "heure", UnitMinute = "minute", UnitHours = "heures", UnitMinutes = "minutes",
        D = "j", H = "h", Min = "min",
        InFormat = "dans {0}", Today = "Aujourd'hui", Tomorrow = "Demain",
        Warning = "Les applis ouvertes seront fermées sans enregistrer.",
        SetTime = "Définissez l'heure", TimeMustBePositive = "La durée doit dépasser 0 minute",
        StatusNormal = "Les applis seront fermées",
        Cancel = "Annuler", Yes = "Oui", No = "Non",
        ErrorTitle = "Erreur d'arrêt", ErrorStart = "Impossible de lancer shutdown.exe", ErrorCode = "Code d'erreur",
        SystemLanguage = "Langue du système",
        Automation = "Automatisation", AutomationOff = "Automatisation : désactivée",
        RecurringFmt = "{0} récurrente(s)", IdleFmt = "déconnexion après {0} d'inactivité",
        RecurringTitle = "Actions récurrentes", NoRecurring = "Aucune action récurrente. Cliquez sur Ajouter.",
        Add = "Ajouter", Remove = "Supprimer",
        IdleTitle = "Déconnecter si inactif", IdleAfter = "Inactivité",
        IdleWarning = "Avertissement", WarnBefore = "Avertir",
        Save = "Enregistrer", BackgroundNote = "Quand l'automatisation est active, WinClose tourne dans la zone de notification et démarre avec Windows.",
        TrayOpen = "Ouvrir WinClose", TrayAutomation = "Automatisation…",
        TrayExit = "Quitter", IdleStatus = "Aucune activité – déconnexion",
        Sec = "s",
        Saver = "Écran de veille « pluie de code »", SaverSub = "Si inactif pendant le décompte", SaverMinutesTip = "Minutes d'inactivité (0 = dès le début du décompte)",
        SaverHint = "Cliquez sur ✕ ou appuyez sur Échap pour revenir",
        SleepNote = "Les applis ouvertes resteront ouvertes.", SleepStatus = "Les applications resteront ouvertes",
        Remote = "Contrôle à distance", RemoteSub = "Service Windows + appairage téléphone (WinCloseRemote)",
        SvcNotInstalled = "Service : non installé", SvcStopped = "Service : installé, arrêté",
        SvcRunning = "Service : en cours", SvcUnknown = "Service : état inconnu",
        InstallService = "Installer le service", UninstallService = "Désinstaller le service",
        StartService = "Démarrer le service", StopService = "Arrêter le service",
        PairHint = "Scannez ce code QR avec WinCloseRemote pour ajouter cet ordinateur.",
        NewPairCode = "Nouveau code d'appairage",
        RelayOn = "Relais cloud : activé", RelayOff = "Relais cloud : désactivé (LAN uniquement)",
        AdminHint = "L'installation/la désinstallation requiert les droits administrateur (UAC).",
        RemoteNote = "Toute personne possédant ce QR code peut piloter ce PC sur votre réseau. Gardez-le privé.",
        Address = "Adresse", Close = "Fermer",
    };

    public static readonly Lang Spanish = new()
    {
        Code = "es-ES", Name = "Español",
        Subtitle = "Acción forzada del sistema a la hora fijada",
        Actions = ["Apagar", "Reiniciar", "Cerrar sesión", "Suspender"],
        Titles = ["Apagado", "Reinicio", "Cierre de sesión", "Suspensión"],
        Schedule = ["Programar apagado", "Programar reinicio", "Programar cierre de sesión", "Programar suspensión"],
        Countdown = ["Apagado", "Reinicio", "Cierre de sesión", "Suspensión"],
        Confirm = ["¿Cancelar el apagado?", "¿Cancelar el reinicio?", "¿Cancelar el cierre de sesión?", "¿Cancelar la suspensión?"],
        Comment = ["WinClose: apagado programado", "WinClose: reinicio programado", "WinClose: cierre de sesión programado", "WinClose: suspensión programada"],
        Modes = ["A una hora", "Tras un tiempo"],
        UnitHour = "hora", UnitMinute = "minuto", UnitHours = "horas", UnitMinutes = "minutos",
        D = "d", H = "h", Min = "min",
        InFormat = "en {0}", Today = "Hoy", Tomorrow = "Mañana",
        Warning = "Las apps abiertas se cerrarán sin guardar.",
        SetTime = "Establece la hora", TimeMustBePositive = "El tiempo debe ser mayor que 0 minutos",
        StatusNormal = "Se cerrarán las aplicaciones",
        Cancel = "Cancelar", Yes = "Sí", No = "No",
        ErrorTitle = "Error de apagado", ErrorStart = "No se pudo iniciar shutdown.exe", ErrorCode = "Código de error",
        SystemLanguage = "Idioma del sistema",
        Automation = "Automatización", AutomationOff = "Automatización: desactivada",
        RecurringFmt = "{0} periódicas", IdleFmt = "cierre de sesión tras {0} de inactividad",
        RecurringTitle = "Acciones periódicas", NoRecurring = "No hay acciones periódicas. Haz clic en Añadir.",
        Add = "Añadir", Remove = "Quitar",
        IdleTitle = "Cerrar sesión por inactividad", IdleAfter = "Inactividad",
        IdleWarning = "Aviso", WarnBefore = "Avisar",
        Save = "Guardar", BackgroundNote = "Con la automatización activa, WinClose se ejecuta en el área de notificación y se inicia con Windows.",
        TrayOpen = "Abrir WinClose", TrayAutomation = "Automatización…",
        TrayExit = "Salir", IdleStatus = "Sin actividad: cerrando sesión",
        Sec = "s",
        Saver = "Salvapantallas «lluvia digital»", SaverSub = "Por inactividad en la cuenta atrás", SaverMinutesTip = "Minutos de inactividad (0 = al iniciar la cuenta atrás)",
        SaverHint = "Haz clic en ✕ o pulsa Esc para volver",
        SleepNote = "Las apps abiertas seguirán abiertas.", SleepStatus = "Las aplicaciones seguirán abiertas",
        Remote = "Control remoto", RemoteSub = "Servicio Windows + vinculación del teléfono (WinCloseRemote)",
        SvcNotInstalled = "Servicio: no instalado", SvcStopped = "Servicio: instalado, detenido",
        SvcRunning = "Servicio: en ejecución", SvcUnknown = "Servicio: estado desconocido",
        InstallService = "Instalar servicio", UninstallService = "Desinstalar servicio",
        StartService = "Iniciar servicio", StopService = "Detener servicio",
        PairHint = "Escanee este código QR con WinCloseRemote para añadir este equipo.",
        NewPairCode = "Nuevo código de vinculación",
        RelayOn = "Relé en la nube: activado", RelayOff = "Relé en la nube: desactivado (solo LAN)",
        AdminHint = "La instalación/desinstalación requiere derechos de administrador (UAC).",
        RemoteNote = "Cualquiera con este código QR puede controlar este PC en su red. Guárdelo en privado.",
        Address = "Dirección", Close = "Cerrar",
    };

    public static readonly Lang Italian = new()
    {
        Code = "it-IT", Name = "Italiano",
        Subtitle = "Azione di sistema forzata all'ora scelta",
        Actions = ["Arresta", "Riavvia", "Disconnetti", "Sospendi"],
        Titles = ["Arresto del sistema", "Riavvio", "Disconnessione", "Sospensione"],
        Schedule = ["Pianifica arresto", "Pianifica riavvio", "Pianifica disconnessione", "Pianifica sospensione"],
        Countdown = ["Arresto", "Riavvio", "Disconnessione", "Sospensione"],
        Confirm = ["Annullare l'arresto?", "Annullare il riavvio?", "Annullare la disconnessione?", "Annullare la sospensione?"],
        Comment = ["WinClose: arresto pianificato", "WinClose: riavvio pianificato", "WinClose: disconnessione pianificata", "WinClose: sospensione pianificata"],
        Modes = ["A un'ora", "Dopo un tempo"],
        UnitHour = "ora", UnitMinute = "minuto", UnitHours = "ore", UnitMinutes = "minuti",
        D = "g", H = "h", Min = "min",
        InFormat = "tra {0}", Today = "Oggi", Tomorrow = "Domani",
        Warning = "Le app aperte verranno chiuse senza salvare.",
        SetTime = "Imposta l'ora", TimeMustBePositive = "Il tempo deve essere maggiore di 0 minuti",
        StatusNormal = "Le app verranno chiuse",
        Cancel = "Annulla", Yes = "Sì", No = "No",
        ErrorTitle = "Errore di arresto", ErrorStart = "Impossibile avviare shutdown.exe", ErrorCode = "Codice di errore",
        SystemLanguage = "Lingua di sistema",
        Automation = "Automazione", AutomationOff = "Automazione: disattivata",
        RecurringFmt = "{0} periodiche", IdleFmt = "disconnessione dopo {0} di inattività",
        RecurringTitle = "Azioni periodiche", NoRecurring = "Nessuna azione periodica. Fai clic su Aggiungi.",
        Add = "Aggiungi", Remove = "Rimuovi",
        IdleTitle = "Disconnetti se inattivo", IdleAfter = "Inattività",
        IdleWarning = "Avviso", WarnBefore = "Avvisa",
        Save = "Salva", BackgroundNote = "Con l'automazione attiva, WinClose è nell'area di notifica e si avvia con Windows.",
        TrayOpen = "Apri WinClose", TrayAutomation = "Automazione…",
        TrayExit = "Esci", IdleStatus = "Nessuna attività – disconnessione",
        Sec = "s",
        Saver = "Salvaschermo «pioggia digitale»", SaverSub = "Se inattivo durante il conto", SaverMinutesTip = "Minuti di inattività (0 = subito all'avvio del conto)",
        SaverHint = "Fai clic su ✕ o premi Esc per tornare",
        SleepNote = "Le app aperte resteranno aperte.", SleepStatus = "Le app resteranno aperte",
        Remote = "Controllo remoto", RemoteSub = "Servizio Windows + abbinamento telefono (WinCloseRemote)",
        SvcNotInstalled = "Servizio: non installato", SvcStopped = "Servizio: installato, arrestato",
        SvcRunning = "Servizio: in esecuzione", SvcUnknown = "Servizio: stato sconosciuto",
        InstallService = "Installa servizio", UninstallService = "Disinstalla servizio",
        StartService = "Avvia servizio", StopService = "Arresta servizio",
        PairHint = "Scansiona questo codice QR con WinCloseRemote per aggiungere questo computer.",
        NewPairCode = "Nuovo codice di abbinamento",
        RelayOn = "Relay cloud: attivo", RelayOff = "Relay cloud: disattivato (solo LAN)",
        AdminHint = "Installazione/disinstallazione richiede diritti di amministratore (UAC).",
        RemoteNote = "Chiunque abbia questo codice QR può controllare questo PC nella rete. Tienilo privato.",
        Address = "Indirizzo", Close = "Chiudi",
    };

    public static readonly Lang Portuguese = new()
    {
        Code = "pt-BR", Name = "Português",
        Subtitle = "Ação forçada do sistema no horário definido",
        Actions = ["Desligar", "Reiniciar", "Sair", "Suspender"],
        Titles = ["Desligamento", "Reinicialização", "Encerrar sessão", "Suspensão"],
        Schedule = ["Agendar desligamento", "Agendar reinicialização", "Agendar encerramento de sessão", "Agendar suspensão"],
        Countdown = ["Desligamento", "Reinicialização", "Encerrar sessão", "Suspensão"],
        Confirm = ["Cancelar o desligamento?", "Cancelar a reinicialização?", "Cancelar o encerramento?", "Cancelar a suspensão?"],
        Comment = ["WinClose: desligamento agendado", "WinClose: reinicialização agendada", "WinClose: encerramento de sessão agendado", "WinClose: suspensão agendada"],
        Modes = ["Em um horário", "Após um tempo"],
        UnitHour = "hora", UnitMinute = "minuto", UnitHours = "horas", UnitMinutes = "minutos",
        D = "d", H = "h", Min = "min",
        InFormat = "em {0}", Today = "Hoje", Tomorrow = "Amanhã",
        Warning = "Os apps abertos serão fechados sem salvar.",
        SetTime = "Defina o horário", TimeMustBePositive = "O tempo deve ser maior que 0 minutos",
        StatusNormal = "Os apps serão fechados",
        Cancel = "Cancelar", Yes = "Sim", No = "Não",
        ErrorTitle = "Erro ao desligar", ErrorStart = "Não foi possível iniciar shutdown.exe", ErrorCode = "Código de erro",
        SystemLanguage = "Idioma do sistema",
        Automation = "Automação", AutomationOff = "Automação: desativada",
        RecurringFmt = "{0} recorrentes", IdleFmt = "sair após {0} de inatividade",
        RecurringTitle = "Ações recorrentes", NoRecurring = "Nenhuma ação recorrente. Clique em Adicionar.",
        Add = "Adicionar", Remove = "Remover",
        IdleTitle = "Sair por inatividade", IdleAfter = "Inatividade",
        IdleWarning = "Aviso", WarnBefore = "Avisar",
        Save = "Salvar", BackgroundNote = "Com a automação ativa, o WinClose fica na área de notificação e inicia com o Windows.",
        TrayOpen = "Abrir o WinClose", TrayAutomation = "Automação…",
        TrayExit = "Sair", IdleStatus = "Sem atividade – saindo",
        Sec = "s",
        Saver = "Proteção de tela “chuva digital”", SaverSub = "Por inatividade na contagem", SaverMinutesTip = "Minutos de inatividade (0 = assim que a contagem começar)",
        SaverHint = "Clique em ✕ ou pressione Esc para voltar",
        SleepNote = "Os apps abertos continuarão abertos.", SleepStatus = "Os aplicativos continuarão abertos",
        Remote = "Controle remoto", RemoteSub = "Serviço do Windows + pareamento do celular (WinCloseRemote)",
        SvcNotInstalled = "Serviço: não instalado", SvcStopped = "Serviço: instalado, parado",
        SvcRunning = "Serviço: em execução", SvcUnknown = "Serviço: estado desconhecido",
        InstallService = "Instalar serviço", UninstallService = "Desinstalar serviço",
        StartService = "Iniciar serviço", StopService = "Parar serviço",
        PairHint = "Escaneie este código QR com o WinCloseRemote para adicionar este computador.",
        NewPairCode = "Novo código de pareamento",
        RelayOn = "Relay na nuvem: ativado", RelayOff = "Relay na nuvem: desativado (somente LAN)",
        AdminHint = "Instalar/desinstalar requer direitos de administrador (UAC).",
        RemoteNote = "Qualquer pessoa com este código QR pode controlar este PC na sua rede. Mantenha-o privado.",
        Address = "Endereço", Close = "Fechar",
    };

    public static readonly Lang Russian = new()
    {
        Code = "ru-RU", Name = "Русский",
        Subtitle = "Принудительное действие в заданное время",
        Actions = ["Выключить", "Перезагрузка", "Выйти", "Сон"],
        Titles = ["Выключение", "Перезагрузка", "Выход из системы", "Спящий режим"],
        Schedule = ["Запланировать выключение", "Запланировать перезагрузку", "Запланировать выход", "Запланировать сон"],
        Countdown = ["Выключение", "Перезагрузка", "Выход", "Спящий режим"],
        Confirm = ["Отменить выключение?", "Отменить перезагрузку?", "Отменить выход?", "Отменить спящий режим?"],
        Comment = ["WinClose: запланированное выключение", "WinClose: запланированная перезагрузка", "WinClose: запланированный выход", "WinClose: запланированный спящий режим"],
        Modes = ["В указанное время", "Через время"],
        UnitHour = "час", UnitMinute = "минута", UnitHours = "часов", UnitMinutes = "минут",
        D = "д", H = "ч", Min = "мин",
        InFormat = "через {0}", Today = "Сегодня", Tomorrow = "Завтра",
        Warning = "Открытые приложения закроются без сохранения.",
        SetTime = "Укажите время", TimeMustBePositive = "Время должно быть больше 0 минут",
        StatusNormal = "Приложения будут закрыты",
        Cancel = "Отмена", Yes = "Да", No = "Нет",
        ErrorTitle = "Ошибка завершения работы", ErrorStart = "Не удалось запустить shutdown.exe", ErrorCode = "Код ошибки",
        SystemLanguage = "Как в системе",
        Automation = "Автоматизация", AutomationOff = "Автоматизация: выкл.",
        RecurringFmt = "периодических: {0}", IdleFmt = "выход после {0} бездействия",
        RecurringTitle = "Периодические действия", NoRecurring = "Нет периодических действий. Нажмите «Добавить».",
        Add = "Добавить", Remove = "Удалить",
        IdleTitle = "Выход при бездействии", IdleAfter = "Бездействие",
        IdleWarning = "Предупреждение", WarnBefore = "Предупредить",
        Save = "Сохранить", BackgroundNote = "Когда автоматизация включена, WinClose работает в области уведомлений и запускается вместе с Windows.",
        TrayOpen = "Открыть WinClose", TrayAutomation = "Автоматизация…",
        TrayExit = "Выход", IdleStatus = "Нет активности — выход из системы",
        Sec = "с",
        Saver = "Заставка «цифровой дождь»", SaverSub = "При бездействии во время отсчёта", SaverMinutesTip = "Минуты бездействия (0 = сразу при начале отсчёта)",
        SaverHint = "Нажмите ✕ или Esc, чтобы вернуться",
        SleepNote = "Открытые приложения останутся открытыми.", SleepStatus = "Приложения останутся открытыми",
        Remote = "Удалённое управление", RemoteSub = "Служба Windows + сопряжение телефона (WinCloseRemote)",
        SvcNotInstalled = "Служба: не установлена", SvcStopped = "Служба: установлена, остановлена",
        SvcRunning = "Служба: работает", SvcUnknown = "Служба: неизвестное состояние",
        InstallService = "Установить службу", UninstallService = "Удалить службу",
        StartService = "Запустить службу", StopService = "Остановить службу",
        PairHint = "Отсканируйте этот QR-код в WinCloseRemote, чтобы добавить этот компьютер.",
        NewPairCode = "Новый код сопряжения",
        RelayOn = "Облачный relay: включён", RelayOff = "Облачный relay: выключен (только LAN)",
        AdminHint = "Установка/удаление требует прав администратора (UAC).",
        RemoteNote = "Любой, у кого есть этот QR-код, может управлять этим ПК в сети. Не делитесь им.",
        Address = "Адрес", Close = "Закрыть",
    };

    public static readonly Lang Chinese = new()
    {
        Code = "zh-CN", Name = "中文（简体）",
        Subtitle = "在指定时间强制执行系统操作",
        Actions = ["关机", "重启", "注销", "睡眠"],
        Titles = ["关机", "重启", "注销", "睡眠"],
        Schedule = ["计划关机", "计划重启", "计划注销", "计划睡眠"],
        Countdown = ["关机", "重启", "注销", "睡眠"],
        Confirm = ["取消关机？", "取消重启？", "取消注销？", "取消睡眠？"],
        Comment = ["WinClose：计划关机", "WinClose：计划重启", "WinClose：计划注销", "WinClose：计划睡眠"],
        Modes = ["指定时间", "倒计时"],
        UnitHour = "时", UnitMinute = "分", UnitHours = "小时", UnitMinutes = "分钟",
        D = "天", H = "小时", Min = "分钟",
        InFormat = "{0}后", Today = "今天", Tomorrow = "明天",
        Warning = "打开的应用将被关闭，且不会保存。",
        SetTime = "设置时间", TimeMustBePositive = "时间必须大于 0 分钟",
        StatusNormal = "应用将被关闭",
        Cancel = "取消", Yes = "是", No = "否",
        ErrorTitle = "关机错误", ErrorStart = "无法启动 shutdown.exe", ErrorCode = "错误代码",
        SystemLanguage = "跟随系统",
        Automation = "自动化", AutomationOff = "自动化：关闭",
        RecurringFmt = "{0} 个定期操作", IdleFmt = "空闲 {0} 后注销",
        RecurringTitle = "定期操作", NoRecurring = "没有定期操作。点击“添加”创建。",
        Add = "添加", Remove = "删除",
        IdleTitle = "空闲时注销", IdleAfter = "空闲时间",
        IdleWarning = "提前警告", WarnBefore = "提前",
        Save = "保存", BackgroundNote = "启用自动化后，WinClose 会在通知区域运行并随 Windows 启动。",
        TrayOpen = "打开 WinClose", TrayAutomation = "自动化…",
        TrayExit = "退出", IdleStatus = "无活动 – 即将注销",
        Sec = "秒",
        Saver = "“数字雨”屏幕保护", SaverSub = "倒计时期间无操作时启动", SaverMinutesTip = "无操作分钟数（0 = 倒计时开始时立即启动）",
        SaverHint = "点击 ✕ 或按 Esc 返回",
        SleepNote = "睡眠期间已打开的应用将保持打开。", SleepStatus = "应用将保持打开",
        Remote = "远程控制", RemoteSub = "Windows 服务 + 手机配对 (WinCloseRemote)",
        SvcNotInstalled = "服务：未安装", SvcStopped = "服务：已安装，已停止",
        SvcRunning = "服务：运行中", SvcUnknown = "服务：状态未知",
        InstallService = "安装服务", UninstallService = "卸载服务",
        StartService = "启动服务", StopService = "停止服务",
        PairHint = "用 WinCloseRemote 扫描此二维码以添加此电脑。",
        NewPairCode = "新配对码",
        RelayOn = "云中继：已开", RelayOff = "云中继：已关（仅局域网）",
        AdminHint = "安装/卸载需要管理员权限 (UAC)。",
        RemoteNote = "拥有此二维码的人可以控制网络中的此电脑，请妥善保管。",
        Address = "地址", Close = "关闭",
    };

    public static readonly Lang Japanese = new()
    {
        Code = "ja-JP", Name = "日本語",
        Subtitle = "指定した時刻にシステム操作を強制実行",
        Actions = ["シャットダウン", "再起動", "サインアウト", "スリープ"],
        Titles = ["シャットダウン", "再起動", "サインアウト", "スリープ"],
        Schedule = ["シャットダウンを予約", "再起動を予約", "サインアウトを予約", "スリープを予約"],
        Countdown = ["シャットダウン", "再起動", "サインアウト", "スリープ"],
        Confirm = ["シャットダウンを取り消しますか？", "再起動を取り消しますか？", "サインアウトを取り消しますか？", "スリープを取り消しますか？"],
        Comment = ["WinClose: 予約されたシャットダウン", "WinClose: 予約された再起動", "WinClose: 予約されたサインアウト", "WinClose: 予約されたスリープ"],
        Modes = ["時刻を指定", "時間を指定"],
        UnitHour = "時", UnitMinute = "分", UnitHours = "時間", UnitMinutes = "分",
        D = "日", H = "時間", Min = "分",
        InFormat = "あと {0}", Today = "今日", Tomorrow = "明日",
        Warning = "開いているアプリは保存されずに閉じられます。",
        SetTime = "時間を設定してください", TimeMustBePositive = "0 分より長い時間を指定してください",
        StatusNormal = "アプリは閉じられます",
        Cancel = "キャンセル", Yes = "はい", No = "いいえ",
        ErrorTitle = "シャットダウン エラー", ErrorStart = "shutdown.exe を起動できませんでした", ErrorCode = "エラー コード",
        SystemLanguage = "システムの言語",
        Automation = "自動化", AutomationOff = "自動化: オフ",
        RecurringFmt = "定期操作 {0} 件", IdleFmt = "{0} 操作がないとサインアウト",
        RecurringTitle = "定期的な操作", NoRecurring = "定期的な操作はありません。[追加] をクリックしてください。",
        Add = "追加", Remove = "削除",
        IdleTitle = "操作がない場合にサインアウト", IdleAfter = "無操作時間",
        IdleWarning = "警告", WarnBefore = "警告",
        Save = "保存", BackgroundNote = "自動化を有効にすると、WinClose は通知領域で動作し、Windows と一緒に起動します。",
        TrayOpen = "WinClose を開く", TrayAutomation = "自動化…",
        TrayExit = "終了", IdleStatus = "操作なし – サインアウトします",
        Sec = "秒",
        Saver = "デジタルレイン画面", SaverSub = "カウントダウン中に操作がないと起動", SaverMinutesTip = "操作がない時間（分）。0 = カウントダウン開始時にすぐ起動",
        SaverHint = "✕ をクリックするか Esc キーで戻ります",
        SleepNote = "スリープ中も開いているアプリはそのまま残ります。", SleepStatus = "アプリは開いたままです",
        Remote = "リモート制御", RemoteSub = "Windows サービス + 電話のペアリング (WinCloseRemote)",
        SvcNotInstalled = "サービス: 未インストール", SvcStopped = "サービス: インストール済み、停止中",
        SvcRunning = "サービス: 実行中", SvcUnknown = "サービス: 不明な状態",
        InstallService = "サービスをインストール", UninstallService = "サービスをアンインストール",
        StartService = "サービスを開始", StopService = "サービスを停止",
        PairHint = "WinCloseRemote でこの QR コードをスキャンして、このコンピューターを追加します。",
        NewPairCode = "新しいペアリングコード",
        RelayOn = "クラウド リレー: オン", RelayOff = "クラウド リレー: オフ (LAN のみ)",
        AdminHint = "インストール/アンインストールには管理者権限が必要です (UAC)。",
        RemoteNote = "この QR コードを持つ人は誰でもネットワーク上のこの PC を制御できます。秘密にしてください。",
        Address = "アドレス", Close = "閉じる",
    };

    public static readonly Lang[] All =
        [English, Polish, German, French, Spanish, Italian, Portuguese, Russian, Chinese, Japanese];
}
