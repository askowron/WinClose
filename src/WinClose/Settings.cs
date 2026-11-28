using Microsoft.Win32;

namespace WinClose;

/// <summary>Ustawienia użytkownika zapisywane w HKCU\Software\WinClose.</summary>
internal static class Settings
{
    private const string KeyPath = @"Software\WinClose";

    /// <summary>Kod wybranego języka (np. „de-DE”) lub null = wg systemu.</summary>
    public static string? Language
    {
        get
        {
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(KeyPath);
                return key?.GetValue("Language") as string is { Length: > 0 } s ? s : null;
            }
            catch { return null; }
        }
        set
        {
            try
            {
                using var key = Registry.CurrentUser.CreateSubKey(KeyPath);
                if (string.IsNullOrEmpty(value)) key.DeleteValue("Language", throwOnMissingValue: false);
                else key.SetValue("Language", value);
            }
            catch { /* brak dostępu do rejestru – wybór obowiązuje tylko w tej sesji */ }
        }
    }

    /// <summary>Wygaszacz „cyfrowy deszcz” uruchamiany przy bezczynności w trakcie odliczania.</summary>
    public static bool RainSaver
    {
        get => GetInt("RainSaver", 0) != 0;
        set => SetInt("RainSaver", value ? 1 : 0);
    }

    /// <summary>Po ilu minutach bezczynności (1–99) włączyć wygaszacz.</summary>
    public static int RainSaverMinutes
    {
        // 0 = wygaszacz od razu po rozpoczęciu odliczania
        get => Math.Clamp(GetInt("RainSaverMinutes", 2), 0, 99);
        set => SetInt("RainSaverMinutes", Math.Clamp(value, 0, 99));
    }

    private static int GetInt(string name, int fallback)
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(KeyPath);
            return key?.GetValue(name) is int v ? v : fallback;
        }
        catch { return fallback; }
    }

    private static void SetInt(string name, int value)
    {
        try
        {
            using var key = Registry.CurrentUser.CreateSubKey(KeyPath);
            key.SetValue(name, value, RegistryValueKind.DWord);
        }
        catch { /* brak dostępu do rejestru */ }
    }
}
