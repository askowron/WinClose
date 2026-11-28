namespace WinClose.Tests;

public class CommandLineParseTests
{
    private static CliOptions Ok(params string[] args)
    {
        var o = CommandLine.Parse(args, out string? error);
        Assert.True(o is not null, $"Unexpected error: {error}");
        Assert.Null(error);
        return o!;
    }

    private static string Fails(params string[] args)
    {
        var o = CommandLine.Parse(args, out string? error);
        Assert.Null(o);
        Assert.False(string.IsNullOrEmpty(error));
        return error!;
    }

    [Fact]
    public void No_arguments_gives_empty_options()
    {
        var o = Ok();
        Assert.Null(o.Action);
        Assert.Null(o.At);
        Assert.Null(o.In);
        Assert.False(o.IsComplete);
        Assert.Null(o.Target());
    }

    [Theory]
    [InlineData("shutdown", "Shutdown")]
    [InlineData("s", "Shutdown")]
    [InlineData("poweroff", "Shutdown")]
    [InlineData("RESTART", "Restart")]
    [InlineData("reboot", "Restart")]
    [InlineData("l", "Logoff")]
    [InlineData("signout", "Logoff")]
    [InlineData("sign-out", "Logoff")]
    [InlineData("z", "Sleep")]
    [InlineData("standby", "Sleep")]
    public void Recognizes_action_aliases(string arg, string expected)
    {
        Assert.Equal(Enum.Parse<PowerAction>(expected), Ok(arg).Action);
    }

    [Fact]
    public void Positional_clock_time_sets_At()
    {
        var o = Ok("shutdown", "22:30");
        Assert.Equal(PowerAction.Shutdown, o.Action);
        Assert.Equal(new TimeOnly(22, 30), o.At);
        Assert.Null(o.In);
        Assert.True(o.IsComplete);
    }

    [Fact]
    public void Positional_duration_sets_In()
    {
        var o = Ok("restart", "1h30m");
        Assert.Equal(TimeSpan.FromMinutes(90), o.In);
        Assert.Null(o.At);
        Assert.True(o.IsComplete);
    }

    [Theory]
    [InlineData("--at", "7:05")]
    [InlineData("--at=7:05")]
    [InlineData("/at", "07.05")]
    public void At_option_accepts_value_forms(params string[] args)
    {
        Assert.Equal(new TimeOnly(7, 5), Ok(args).At);
    }

    [Theory]
    [InlineData("--in", "45m")]
    [InlineData("--in=45m")]
    [InlineData("/IN", "45")]
    public void In_option_accepts_value_forms(params string[] args)
    {
        Assert.Equal(TimeSpan.FromMinutes(45), Ok(args).In);
    }

    [Theory]
    [InlineData("-h")]
    [InlineData("--help")]
    [InlineData("/?")]
    public void Help_flag(string arg) => Assert.True(Ok(arg).Help);

    [Theory]
    [InlineData("-a")]
    [InlineData("--cancel")]
    [InlineData("--abort")]
    public void Cancel_flag(string arg) => Assert.True(Ok(arg).Cancel);

    [Fact]
    public void Simple_flags()
    {
        Assert.True(Ok("--automation").Automation);
        Assert.True(Ok("--background").Background);
    }

    [Theory]
    [InlineData("en")]
    [InlineData("pl")]
    [InlineData("pt-BR")]
    public void Lang_option_accepts_known_language(string code)
    {
        Assert.Equal(code, Ok("--lang", code).Lang);
    }

    [Fact]
    public void Lang_option_rejects_unknown_language() => Fails("--lang", "xx");

    [Fact]
    public void Lang_option_requires_value() => Fails("--lang");

    [Fact]
    public void No_window_allowed_for_system_scheduled_actions()
    {
        Assert.True(Ok("s", "2h", "--no-window").NoWindow);
        Assert.True(Ok("restart", "22:00", "-q").NoWindow);
    }

    [Theory]
    [InlineData("logoff")]
    [InlineData("sleep")]
    public void No_window_rejected_for_app_performed_actions(string action)
    {
        Assert.Contains("--no-window", Fails(action, "1h", "--no-window"));
    }

    [Fact]
    public void No_window_requires_action_and_time()
    {
        Fails("shutdown", "--no-window");
        Fails("2h", "--no-window");
    }

    [Fact]
    public void No_window_allowed_with_cancel() => Assert.True(Ok("--cancel", "--no-window").Cancel);

    [Theory]
    [InlineData("shutdown", "restart")]               // dwie akcje
    [InlineData("22:30", "1h")]                       // dwa czasy
    [InlineData("--at", "22:30", "--in", "5m")]
    [InlineData("--unknown")]
    [InlineData("whatever")]
    [InlineData("--at", "25:00")]
    [InlineData("--at")]
    [InlineData("--in", "abc")]
    [InlineData("--in")]
    [InlineData("0")]                                 // opóźnienie musi być > 0
    [InlineData("0m")]
    public void Invalid_arguments_fail(params string[] args) => Fails(args);

    [Fact]
    public void Target_for_delay_is_now_plus_delay()
    {
        var o = Ok("--in", "10m");
        var before = DateTime.Now;
        var target = o.Target()!.Value;
        var after = DateTime.Now;
        Assert.InRange(target, before.AddMinutes(10), after.AddMinutes(10));
    }

    [Fact]
    public void Target_for_clock_time_is_within_next_24_hours()
    {
        var now = DateTime.Now;
        // godzina sprzed minuty → jutro; za godzinę → dziś (o ile nie przechodzi przez północ)
        var past = TimeOnly.FromDateTime(now.AddMinutes(-1));
        var o = new CliOptions { At = past };
        var target = o.Target()!.Value;

        Assert.True(target > now);
        Assert.True(target <= now.AddDays(1));
        Assert.Equal(past.Hour, target.Hour);
        Assert.Equal(past.Minute, target.Minute);
    }

    [Fact]
    public void Usage_mentions_every_action()
    {
        foreach (var a in new[] { "shutdown", "restart", "logoff", "sleep" })
            Assert.Contains(a, CommandLine.Usage);
    }
}
