using System.Text.Json;

namespace WinClose.Tests;

public class RemoteTests
{
    private static CliOptions Ok(params string[] args)
    {
        var o = CommandLine.Parse(args, out string? error);
        Assert.True(o is not null, $"Unexpected error: {error}");
        return o!;
    }

    private static string Fails(params string[] args)
    {
        var o = CommandLine.Parse(args, out string? error);
        Assert.Null(o);
        Assert.False(string.IsNullOrEmpty(error));
        return error!;
    }

    [Theory]
    [InlineData("--service")]
    [InlineData("--remote-service")]
    public void Service_flag(string arg) => Assert.True(Ok(arg).Service);

    [Theory]
    [InlineData("--remote-host")]
    public void Remote_foreground_flag(string arg) => Assert.True(Ok(arg).RemoteForeground);

    [Theory]
    [InlineData("--install-service", "InstallService")]
    [InlineData("--uninstall-service", "UninstallService")]
    [InlineData("--start-service", "StartService")]
    [InlineData("--stop-service", "StopService")]
    [InlineData("--pairing-code", "PairingCode")]
    [InlineData("--rotate-token", "RotateToken")]
    [InlineData("--relay-off", "RelayOff")]
    public void Service_operation_flags(string arg, string property)
    {
        var o = Ok(arg);
        var value = typeof(CliOptions).GetProperty(property)!.GetValue(o);
        Assert.True(value is true);
    }

    [Fact]
    public void Relay_flag_takes_project_and_key()
    {
        var o = Ok("--relay", "my-project", "AIzaSy-key");
        Assert.Equal("my-project", o.RelayProjectId);
        Assert.Equal("AIzaSy-key", o.RelayApiKey);
        Assert.True(o.RelayConfigured);
    }

    [Fact]
    public void Relay_flag_requires_two_values() => Fails("--relay", "only-project");

    [Fact]
    public void Two_service_operations_fail() =>
        Assert.Contains("Only one", Fails("--install-service", "--start-service"));

    [Theory]
    [InlineData("sleep", "Sleep")]
    [InlineData("hibernate", "Hibernate")]
    [InlineData("logoff", "Logoff")]
    [InlineData("shutdown", "Shutdown")]
    [InlineData("SLEEP", "Sleep")]
    [InlineData("wyloguj", "Logoff")]
    public void Remote_action_names_parse(string text, string expectedEnumName)
    {
        Assert.True(ShutdownService.TryParseRemoteAction(text, out var action));
        Assert.Equal(expectedEnumName, action.ToString());
        Assert.Equal(text.ToLowerInvariant() == "wyloguj" ? "logoff" : text.ToLowerInvariant(),
                     ShutdownService.RemoteActionName(action));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("restart")]
    [InlineData("explode")]
    public void Unknown_remote_action_rejected(string? text) =>
        Assert.False(ShutdownService.TryParseRemoteAction(text, out _));

    [Fact]
    public void Payload_contains_pairing_fields_without_relay()
    {
        string json = RemoteConfig.BuildPayload("DESKTOP-1", "192.168.1.10", 8765, "abc123", null);
        using var doc = JsonDocument.Parse(json);
        var r = doc.RootElement;
        Assert.Equal("WinClose", r.GetProperty("app").GetString());
        Assert.Equal(RemoteConfig.PayloadVersion, r.GetProperty("v").GetInt32());
        Assert.Equal("DESKTOP-1", r.GetProperty("name").GetString());
        Assert.Equal("192.168.1.10", r.GetProperty("host").GetString());
        Assert.Equal(8765, r.GetProperty("port").GetInt32());
        Assert.Equal("abc123", r.GetProperty("token").GetString());
        Assert.False(r.TryGetProperty("relay", out _));
    }

    [Fact]
    public void Payload_contains_relay_when_configured()
    {
        var relay = new RelayConfig { ProjectId = "p1", ApiKey = "k1", ComputerId = "c1" };
        string json = RemoteConfig.BuildPayload("PC", "10.0.0.2", 8765, "tok", relay);
        using var doc = JsonDocument.Parse(json);
        var r = doc.RootElement.GetProperty("relay");
        Assert.Equal("p1", r.GetProperty("projectId").GetString());
        Assert.Equal("k1", r.GetProperty("apiKey").GetString());
        Assert.Equal("c1", r.GetProperty("computerId").GetString());
    }

    [Fact]
    public void Token_equality_is_exact()
    {
        Assert.True(RemoteConfig.TokenEquals("secret-token", "secret-token"));
        Assert.False(RemoteConfig.TokenEquals("secret-token", "secret-tokem"));
        Assert.False(RemoteConfig.TokenEquals("secret-token", null));
        Assert.False(RemoteConfig.TokenEquals(null, "secret-token"));
        Assert.False(RemoteConfig.TokenEquals("", "x"));
    }

    [Fact]
    public void Command_verifier_matches_sha256_of_token_and_nonce()
    {
        string verifier = RemoteConfig.CommandVerifier("secret-token", "nonce-123");
        string expected = Convert.ToHexString(
            System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes("secret-token:nonce-123")))
            .ToLowerInvariant();
        Assert.Equal(expected, verifier);
        Assert.Equal(64, verifier.Length);
        Assert.NotEqual(verifier, RemoteConfig.CommandVerifier("secret-token", "nonce-124"));
        Assert.NotEqual(verifier, RemoteConfig.CommandVerifier("other-token", "nonce-123"));
    }

    [Fact]
    public void New_tokens_are_long_and_unique()
    {
        string a = RemoteConfig.NewToken();
        string b = RemoteConfig.NewToken();
        Assert.Equal(64, a.Length);
        Assert.NotEqual(a, b);
        Assert.All(a, c => Assert.True(Uri.IsHexDigit(c)));
    }

    [Fact]
    public void Built_in_relay_is_used_without_user_keys()
    {
        var relay = RemoteConfig.ResolveRelay(null, null, "pc-1", disabled: false, "appit-proj", "AIza-builtin");
        Assert.NotNull(relay);
        Assert.Equal("appit-proj", relay!.ProjectId);
        Assert.Equal("AIza-builtin", relay.ApiKey);
        Assert.Equal("pc-1", relay.ComputerId);
    }

    [Fact]
    public void Custom_relay_overrides_built_in()
    {
        var relay = RemoteConfig.ResolveRelay("my-proj", "my-key", "pc-1", disabled: false, "appit-proj", "AIza-builtin");
        Assert.NotNull(relay);
        Assert.Equal("my-proj", relay!.ProjectId);
        Assert.Equal("my-key", relay.ApiKey);
    }

    [Fact]
    public void Relay_disabled_wins_over_built_in_and_custom()
    {
        Assert.Null(RemoteConfig.ResolveRelay(null, null, "pc-1", disabled: true, "appit-proj", "AIza-builtin"));
        Assert.Null(RemoteConfig.ResolveRelay("my-proj", "my-key", "pc-1", disabled: true, "appit-proj", "AIza-builtin"));
    }

    [Theory]
    [InlineData(null, null, null, false, "", "")]                    // nic nie skonfigurowano
    [InlineData("appit-proj", "AIza-builtin", null, false, "appit-proj", "AIza-builtin")] // brak computerId
    [InlineData("", "", "pc-1", false, "", "")]                      // puste = brak
    public void Relay_unresolved_without_transport_or_computer(string? project, string? key, string? computer, bool disabled, string builtInProject, string builtInKey) =>
        Assert.Null(RemoteConfig.ResolveRelay(project, key, computer, disabled, builtInProject, builtInKey));

    [Fact]
    public void Usage_mentions_service_and_pairing()
    {
        Assert.Contains("--install-service", CommandLine.Usage);
        Assert.Contains("--pairing-code", CommandLine.Usage);
        Assert.Contains("--relay", CommandLine.Usage);
    }
}
