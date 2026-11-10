using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.Json;
using Microsoft.Win32;

namespace WinClose;

/// <summary>Cykliczna akcja: o godzinie <see cref="Time"/> w wybrane dni tygodnia.</summary>
internal sealed class RecurringAction
{
    public bool Enabled { get; set; } = true;
    public PowerAction Action { get; set; } = PowerAction.Shutdown;
    public int Hour { get; set; } = 23;
    public int Minute { get; set; }
    /// <summary>Bity dni: 0 = poniedziałek … 6 = niedziela.</summary>
    public int Days { get; set; } = 0b0011111;
    /// <summary>Ile minut wcześniej pokazać odliczanie (1–60).</summary>
    public int WarningMinutes { get; set; } = 5;

    public static int DayBit(DayOfWeek d) => 1 << (((int)d + 6) % 7);
    public bool RunsOn(DayOfWeek d) => (Days & DayBit(d)) != 0;
}

internal sealed class AutomationSettings
{
    public List<RecurringAction> Recurring { get; set; } = [];
    public bool IdleLogoff { get; set; }
    public int IdleMinutes { get; set; } = 30;
    public int IdleWarningSeconds { get; set; } = 60;

    public bool AnyEnabled => IdleLogoff || Recurring.Any(r => r.Enabled && r.Days != 0);
}

/// <summary>
/// Ustawienia automatyzacji (HKCU\Software\WinClose\Automation, JSON),
/// autostart agenta (HKCU\...\Run) i komunikacja z agentem w tle.
/// </summary>
internal static class Automation
{
    private const string KeyPath = @"Software\WinClose";
    private const string RunPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string RunName = "WinClose";
    public const string AgentMutexName = @"Local\WinClose.Agent";
    public const string ReloadEventName = @"Local\WinClose.Agent.Reload";

    private static readonly JsonSerializerOptions Json = new() { WriteIndented = false };

    public static AutomationSettings Load()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(KeyPath);
            if (key?.GetValue("Automation") is string s && s.Length > 0)
                return JsonSerializer.Deserialize<AutomationSettings>(s, Json) ?? new();
        }
        catch { /* uszkodzone ustawienia → domyślne */ }
        return new();
    }

    public static void Save(AutomationSettings settings)
    {
        using var key = Registry.CurrentUser.CreateSubKey(KeyPath);
        key.SetValue("Automation", JsonSerializer.Serialize(settings, Json));
    }

    /// <summary>Zapisuje ustawienia i dostosowuje autostart oraz działającego agenta.</summary>
    public static void Apply(AutomationSettings settings)
    {
        Save(settings);
        SetAutostart(settings.AnyEnabled);

        if (settings.AnyEnabled && !IsAgentRunning())
            StartAgent();
        else
            SignalReload(); // agent przeładuje ustawienia (albo zakończy się, gdy nic nie jest włączone)
    }

    public static void SetAutostart(bool on)
    {
        try
        {
            using var run = Registry.CurrentUser.CreateSubKey(RunPath);
            if (on) run.SetValue(RunName, $"\"{Environment.ProcessPath}\" --background");
            else run.DeleteValue(RunName, throwOnMissingValue: false);
        }
        catch { /* brak dostępu – agent działa do wylogowania */ }
    }

    public static bool IsAgentRunning()
    {
        try
        {
            using var m = Mutex.OpenExisting(AgentMutexName);
            return true;
        }
        catch { return false; }
    }

    public static void StartAgent()
    {
        try { Process.Start(new ProcessStartInfo(Environment.ProcessPath!, "--background") { UseShellExecute = false }); }
        catch { /* ignoruj */ }
    }

    public static void SignalReload()
    {
        try
        {
            using var ev = EventWaitHandle.OpenExisting(ReloadEventName);
            ev.Set();
        }
        catch { /* agent nie działa */ }
    }

    // ── Bezczynność ──

    [StructLayout(LayoutKind.Sequential)]
    private struct LASTINPUTINFO { public uint cbSize; public uint dwTime; }

    [DllImport("user32.dll")]
    private static extern bool GetLastInputInfo(ref LASTINPUTINFO plii);

    /// <summary>Znacznik czasu (GetTickCount) ostatniej aktywności myszy/klawiatury w tej sesji.</summary>
    public static uint LastInputTick()
    {
        var lii = new LASTINPUTINFO { cbSize = (uint)Marshal.SizeOf<LASTINPUTINFO>() };
        return GetLastInputInfo(ref lii) ? lii.dwTime : (uint)Environment.TickCount;
    }

    /// <summary>Czas bez aktywności użytkownika.</summary>
    public static TimeSpan IdleTime() => TimeSpan.FromMilliseconds(unchecked((uint)Environment.TickCount - LastInputTick()));
}
