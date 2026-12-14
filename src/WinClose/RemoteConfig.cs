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

    /// <summary>
    /// Weryfikator polecenia relay: SHA-256(token:nonce) hex. Telefon zapisuje w Firestore
    /// nonce + weryfikator zamiast tokenu — odczytanie dokumentu nie ujawnia tokenu
    /// (token ma 256 bitów entropii) ani nie pozwala zbudować weryfikatora dla innego nonce.
    /// </summary>
    public static string CommandVerifier(string token, string nonce) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"{token}:{nonce}"))).ToLowerInvariant();

    /// <summary>Porównanie tokenów w czasie stałym.</summary>
    public static bool TokenEquals(string? a, string? b)
    {
        if (a is null || b is null) return false;
        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(a), Encoding.UTF8.GetBytes(b));
    }

    // ── Relay Firebase ──────────────────────────────────────
    //
    // Domyślnie (po instalacji) relay działa bez wpisywania czegokolwiek przez użytkownika:
    // identyfikatory wbudowanego projektu AppIT poniżej + automatycznie generowany
    // RelayComputerId (tworzy go usługa przy pierwszym starcie).
    // --relay <projectId> <apiKey> nadpisuje wbudowany projekt własnym,
    // a --relay-off trwale wyłącza relay także wbudowany (flaga RelayDisabled).

    /// <summary>Wbudowany projekt Firebase AppIT (identyfikatory klienta — nie są sekretami).</summary>
    public const string BuiltInRelayProjectId = "winclose-5c45e";
    // Klucz Web API projektu winclose-5c45e (Your apps → aplikacja Web → firebaseConfig.apiKey).
    // Publiczny identyfikator klienta — pojawi się w kodzie QR każdej instalacji.
    public const string BuiltInRelayApiKey = "AIzaSyBpE4y8dDcH7aqS1qtS-EJdT8fybq7-N5Y";

    /// <summary>Efektywna konfiguracja relay: HKLM (własna) > wbudowana; null, gdy wyłączony lub brak computerId.</summary>
    public static RelayConfig? Relay => ResolveRelay(
        ReadMachineString("RelayProjectId"), ReadMachineString("RelayApiKey"),
        ReadMachineString("RelayComputerId"), ReadMachineInt("RelayDisabled") == 1,
        BuiltInRelayProjectId, BuiltInRelayApiKey);

    internal static RelayConfig? ResolveRelay(string? projectId, string? apiKey, string? computerId,
        bool disabled, string builtInProjectId, string builtInApiKey)
    {
        if (disabled) return null;
        string? project = NonEmpty(projectId) ?? NonEmpty(builtInProjectId);
        string? key = NonEmpty(apiKey) ?? NonEmpty(builtInApiKey);
        string? computer = NonEmpty(computerId);
        if (project is null || key is null || computer is null) return null;
        return new RelayConfig { ProjectId = project, ApiKey = key, ComputerId = computer };
    }

    private static string? NonEmpty(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    /// <summary>
    /// Identyfikator komputera w relayu: istniejący albo nowo wygenerowany i zapisany
    /// (wymaga administratora — woła to usługa przy starcie). Null, gdy relay wyłączony.
    /// </summary>
    public static string? GetOrCreateRelayComputerId()
    {
        if (ReadMachineInt("RelayDisabled") == 1) return ReadMachineString("RelayComputerId");
        if (ReadMachineString("RelayComputerId") is string existing) return existing;
        string fresh = Guid.NewGuid().ToString("N");
        WriteMachineString("RelayComputerId", fresh);
        return fresh;
    }

    /// <summary>Zapisuje własną konfigurację relay (wymaga administratora) i nadaje identyfikator komputera.</summary>
    public static RelayConfig SaveRelay(string projectId, string apiKey)
    {
        string computerId = ReadMachineString("RelayComputerId") ?? Guid.NewGuid().ToString("N");
        WriteMachineString("RelayProjectId", projectId.Trim());
        WriteMachineString("RelayApiKey", apiKey.Trim());
        WriteMachineString("RelayComputerId", computerId);
        WriteMachineInt("RelayDisabled", 0);
        return new RelayConfig { ProjectId = projectId.Trim(), ApiKey = apiKey.Trim(), ComputerId = computerId };
    }

    public static void ClearRelay()
    {
        WriteMachineString("RelayProjectId", "");
        WriteMachineString("RelayApiKey", "");
        WriteMachineString("RelayComputerId", "");
        WriteMachineInt("RelayDisabled", 1);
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

    private static void WriteMachineInt(string name, int value)
    {
        using var key = Registry.LocalMachine.CreateSubKey(MachineKeyPath);
        key.SetValue(name, value, RegistryValueKind.DWord);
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
