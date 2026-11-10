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
}
