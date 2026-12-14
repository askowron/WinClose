using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using Microsoft.Win32;

namespace WinClose;

/// <summary>Konfiguracja relay w chmurze (Firebase/Firestore); opcjonalna, poza trybem LAN.</summary>
internal sealed class RelayConfig
{
    public required string ProjectId { get; init; }
    public required string ApiKey { get; init; }
    public required string ComputerId { get; init; }
}

/// <summary>
/// Konfiguracja zdalnego sterowania: port, token parowania i relay Firebase.
///
/// Token maszynowy (HKLM\Software\WinCloseRemote) tworzy/zna usługa działająca
/// jako SYSTEM – z tego rejestru UI (tryb użytkownika) tylko go odczytuje.
/// Token użytkownika (HKCU) służy trybowi foreground (--remote-host) do testów.
/// </summary>
internal static class RemoteConfig
{
    public const string ServiceName = "WinCloseRemote";
    public const string ServiceDisplayName = "WinClose Remote";
    public const int DefaultPort = 8765;
    public const int PayloadVersion = 2;

    private const string MachineKeyPath = @"SOFTWARE\WinCloseRemote";
    private const string UserKeyPath = @"Software\WinClose";

    public static string ComputerName => Environment.MachineName;

    /// <summary>Port serwera: HKLM > HKCU > domyślny.</summary>
    public static int Port
    {
        get
        {
            int p = ReadMachineInt("RemotePort") ?? ReadUserInt("RemotePort") ?? DefaultPort;
            return Math.Clamp(p, 1, 65535);
        }
    }

    // ── Token parowania ─────────────────────────────────────

    public static string? MachineToken => ReadMachineString("Token");
    public static string? UserToken => ReadUserString("RemoteToken");

    /// <summary>Token maszynowy, jeśli istnieje; inaczej użytkownika (tryb testowy).</summary>
    public static string? EffectiveToken => MachineToken ?? UserToken;

    /// <summary>Token do kodu QR: maszynowy, albo (gdy brak usługi) tworzy token użytkownika.</summary>
    public static string EffectiveTokenForPairing() => EffectiveToken ?? GetOrCreateUserToken();

    public static string GetOrCreateMachineToken()
    {
        if (ReadMachineString("Token") is string t && t.Length >= 16) return t;
        string fresh = NewToken();
        WriteMachineString("Token", fresh);
        return fresh;
    }

    public static string GetOrCreateUserToken()
    {
        if (ReadUserString("RemoteToken") is string t && t.Length >= 16) return t;
        string fresh = NewToken();
        WriteUserString("RemoteToken", fresh);
        return fresh;
    }

    /// <summary>Nowy token maszynowy (wymaga administratora); usługa musi zostać zrestartowana.</summary>
    public static string RotateMachineToken()
    {
        string fresh = NewToken();
        WriteMachineString("Token", fresh);
        return fresh;
    }

    public static string RotateUserToken()
    {
        string fresh = NewToken();
        WriteUserString("RemoteToken", fresh);
        return fresh;
    }

    /// <summary>Token: 32 losowe bajty, hex (64 znaki).</summary>
    public static string NewToken() => Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();

    /// <summary>Porównanie tokenów w czasie stałym.</summary>
    public static bool TokenEquals(string? a, string? b)
    {
        if (a is null || b is null) return false;
        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(a), Encoding.UTF8.GetBytes(b));
    }

    // ── Relay Firebase (opcjonalny) ─────────────────────────

    /// <summary>Konfiguracja relay z HKLM; null, gdy nie skonfigurowano w pełni.</summary>
    public static RelayConfig? Relay
    {
        get
        {
            string? project = ReadMachineString("RelayProjectId");
            string? key = ReadMachineString("RelayApiKey");
            string? computer = ReadMachineString("RelayComputerId");
            if (string.IsNullOrWhiteSpace(project) || string.IsNullOrWhiteSpace(key) || string.IsNullOrWhiteSpace(computer))
                return null;
            return new RelayConfig { ProjectId = project, ApiKey = key, ComputerId = computer };
        }
    }

    /// <summary>Zapisuje konfigurację relay (wymaga administratora) i nadaje identyfikator komputera.</summary>
    public static RelayConfig SaveRelay(string projectId, string apiKey)
    {
        string computerId = ReadMachineString("RelayComputerId") ?? Guid.NewGuid().ToString("N");
        WriteMachineString("RelayProjectId", projectId.Trim());
        WriteMachineString("RelayApiKey", apiKey.Trim());
        WriteMachineString("RelayComputerId", computerId);
        return new RelayConfig { ProjectId = projectId.Trim(), ApiKey = apiKey.Trim(), ComputerId = computerId };
    }

    public static void ClearRelay()
    {
        WriteMachineString("RelayProjectId", "");
        WriteMachineString("RelayApiKey", "");
        WriteMachineString("RelayComputerId", "");
    }

    // ── Adres LAN ───────────────────────────────────────────

    /// <summary>Najbardziej prawdopodobny adres IPv4 w sieci lokalnej (trasa domyślna, bez wysyłania pakietów).</summary>
    public static string GetLanIp()
    {
        try
        {
            using var udp = new UdpClient(AddressFamily.InterNetwork);
            udp.Connect("8.8.8.8", 80);
            if (udp.Client.LocalEndPoint is IPEndPoint ep && !IPAddress.IsLoopback(ep.Address))
                return ep.Address.ToString();
        }
        catch { /* brak sieci / brak trasy – poniżej lista interfejsów */ }

        return LanIps().FirstOrDefault() ?? "127.0.0.1";
    }

    /// <summary>Wszystkie adresy IPv4 aktywnych interfejsów (poza pętlą zwrotną).</summary>
    public static IReadOnlyList<string> LanIps()
    {
        var result = new List<string>();
        try
        {
            foreach (var iface in System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces())
            {
                if (iface.OperationalStatus != System.Net.NetworkInformation.OperationalStatus.Up) continue;
                foreach (var u in iface.GetIPProperties().UnicastAddresses)
                {
                    if (u.Address.AddressFamily != AddressFamily.InterNetwork) continue;
                    if (IPAddress.IsLoopback(u.Address)) continue;
                    string s = u.Address.ToString();
                    if (!result.Contains(s)) result.Add(s);
                }
            }
        }
        catch { /* brak dostępu – pusta lista */ }
        return result;
    }

    // ── Ładunek kodu QR ─────────────────────────────────────

    /// <summary>
    /// Treść kodu QR (JSON, WinCloseRemote parsuje ten format):
    /// {app, v, name, host, port, token, relay?{projectId, apiKey, computerId}}
    /// </summary>
    public static string BuildPayload(string name, string host, int port, string token, RelayConfig? relay)
    {
        var o = new JsonObject
        {
            ["app"] = "WinClose",
            ["v"] = PayloadVersion,
            ["name"] = name,
            ["host"] = host,
            ["port"] = port,
            ["token"] = token,
        };
        if (relay is not null)
        {
            o["relay"] = new JsonObject
            {
                ["projectId"] = relay.ProjectId,
                ["apiKey"] = relay.ApiKey,
                ["computerId"] = relay.ComputerId,
            };
        }
        return o.ToJsonString();
    }

    public static string BuildPayloadForThisComputer(string? host = null) =>
        BuildPayload(ComputerName, host ?? GetLanIp(), Port, EffectiveTokenForPairing(), Relay);

    // ── Rejestr ─────────────────────────────────────────────

    private static string? ReadMachineString(string name)
    {
        try
        {
            using var key = Registry.LocalMachine.OpenSubKey(MachineKeyPath);
            return key?.GetValue(name) as string is { Length: > 0 } s ? s : null;
        }
        catch { return null; }
    }

    private static int? ReadMachineInt(string name)
    {
        try
        {
            using var key = Registry.LocalMachine.OpenSubKey(MachineKeyPath);
            return key?.GetValue(name) is int v ? v : null;
        }
        catch { return null; }
    }

    private static void WriteMachineString(string name, string value)
    {
        using var key = Registry.LocalMachine.CreateSubKey(MachineKeyPath);
        key.SetValue(name, value);
    }

    private static string? ReadUserString(string name)
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(UserKeyPath);
            return key?.GetValue(name) as string is { Length: > 0 } s ? s : null;
        }
        catch { return null; }
    }

    private static int? ReadUserInt(string name)
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(UserKeyPath);
            return key?.GetValue(name) is int v ? v : null;
        }
        catch { return null; }
    }

    private static void WriteUserString(string name, string value)
    {
        try
        {
            using var key = Registry.CurrentUser.CreateSubKey(UserKeyPath);
            key.SetValue(name, value);
        }
        catch { /* brak dostępu – token działa tylko w tym procesie */ }
    }
}
